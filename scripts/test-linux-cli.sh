#!/usr/bin/env bash
set -euo pipefail
unset DISPLAY WAYLAND_DISPLAY LAUNCHERGO_GAME_RUNTIME
cli=$(realpath "${1:?pass the packaged launchergo-cli executable}")
repo=$(cd "$(dirname "$0")/.." && pwd)
root=$(mktemp -d)
export XDG_DATA_HOME="$root/data" LAUNCHERGO_WORKSPACE="$root/workspace"
mkdir -p "$XDG_DATA_HOME" "$root/caller"
cd "$root/caller"
export PATH="$(dirname "$cli"):$PATH"
mode=${2:-foreground}
export DOTNET_ROOT=${DOTNET_ROOT:-$(dirname "$(readlink -f "$(command -v dotnet)")")}
manager=
unit=
game=
tunnel=
cleanup() {
    status=$?
    if ((status)); then
        [[ ! -e $root/service.log ]] || tail -40 "$root/service.log" >&2
        [[ -z $unit ]] || journalctl --user -u "$unit" -n 40 --no-pager >&2
    fi
    if [[ -n $game ]]; then timeout 20 "$cli" instance stop "$game" >/dev/null 2>&1 || true; fi
    if [[ -n $tunnel ]]; then timeout 10 "$cli" frp stop "$tunnel" >/dev/null 2>&1 || true; fi
    if [[ -n $unit ]]; then
        systemctl --user stop "$unit" || true
        rm -f -- "$XDG_RUNTIME_DIR/systemd/user/$unit"
        systemctl --user daemon-reload
    elif [[ -n $manager ]]; then
        kill -TERM "$manager" 2>/dev/null || true
        wait "$manager" || true
    fi
    rm -rf -- "$root"
}
trap cleanup EXIT
expect_code() {
    local expected=$1 actual=0
    shift
    "$@" >"$root/reply" 2>&1 || actual=$?
    if ((actual != expected)); then cat "$root/reply" >&2; echo "Expected $expected, got $actual: $*" >&2; return 1; fi
}
wait_ready() {
    for ((i=0; i<60; i++)); do
        if "$cli" service status >"$root/status" 2>/dev/null; then grep -Fq "$LAUNCHERGO_WORKSPACE" "$root/status"; return; fi
        sleep .1
    done
    echo "Manager did not start" >&2
    return 1
}
start_manager() {
    if [[ $mode == --systemd ]]; then
        systemctl --user start "$unit"
    else
        "$cli" serve >>"$root/service.log" 2>&1 &
        manager=$!
    fi
    wait_ready
}
stop_manager() {
    if [[ $mode == --systemd ]]; then
        systemctl --user stop "$unit"
    else
        kill -TERM "$manager"
        wait "$manager"
        manager=
    fi
}
wait_log() {
    for ((i=0; i<50; i++)); do
        if grep -Fq -- "$1" "$directory/Logs/server-main.log"; then return; fi
        sleep .1
    done
    echo "Game did not receive $1" >&2
    return 1
}
if [[ $mode == --systemd ]]; then
    unit="launchergo-cli-test-${root##*/}.service"
    unit_path="$XDG_RUNTIME_DIR/systemd/user/$unit"
    mkdir -p "$(dirname "$unit_path")"
    # Exercise the shipped unit's process lifetime and restart policy with isolated state.
    sed -e '/^EnvironmentFile=/d' -e '/^ExecStart=/d' "$(dirname "$cli")/launchergo-cli.service" > "$unit_path"
    cat >> "$unit_path" <<EOF

[Service]
ExecStart="$cli" serve
Environment="LAUNCHERGO_WORKSPACE=$LAUNCHERGO_WORKSPACE" "XDG_DATA_HOME=$XDG_DATA_HOME" "DOTNET_ROOT=$DOTNET_ROOT" "PATH=$PATH"
EOF
    systemctl --user daemon-reload
    systemd-analyze --user verify "$unit_path"
fi
"$cli" --help | grep -F 'instance start'
"$cli" --version
expect_code 3 "$cli" service status
test -z "$("$cli" instance list)"
expect_code 1 "$cli" instance status missing
mkdir -p "$root/no-runtime"
expect_code 131 env DOTNET_ROOT_X64="$root/no-runtime" DISPLAY=:99 "$cli" --version
grep -Fq 'aspnetcore-runtime-110' "$root/reply"

dotnet publish "$repo/scripts/test-fixtures/CliGame/VintagestoryServer.csproj" -o "$root/game" -p:NuGetAudit=false >/dev/null
tar -czf vs_server_linux-x64_1.22.7.tar.gz -C "$root/game" .
"$cli" package import vs_server_linux-x64_1.22.7.tar.gz
test "$("$cli" package list)" = 1.22.7
# These pipes must reach EOF while the standalone ServerHost and game are still running.
mkdir isolated
echo '{}' > isolated/serverconfig.json
"$cli" instance import ./isolated 1.22.7 >/dev/null
game=isolated
python3 - "$cli" <<'PY'
import subprocess, sys
result = subprocess.run([sys.argv[1], "instance", "start", "isolated"], capture_output=True, timeout=45)
assert result.returncode == 0 and b"started" in result.stdout, result
PY
"$cli" instance stop isolated
game=

# Use a free loopback port to test MCP handoff independently of other workspaces.
mkdir -p "$LAUNCHERGO_WORKSPACE/.launchergo-cli"
python3 - "$LAUNCHERGO_WORKSPACE/.launchergo-cli/preferences.json" <<'PY'
import json, socket, sys
with socket.socket() as sock, open(sys.argv[1], "w") as prefs:
    sock.bind(("127.0.0.1", 0))
    json.dump({"Mcp": {"Port": sock.getsockname()[1]}, "AutoRestartServerAfterCrash": True}, prefs)
PY
start_manager
expect_code 1 "$cli" serve
grep -Fq 'already manages' "$root/reply"
test "$("$cli" mcp status)" = stopped
test "$("$cli" mcp start)" = running
"$cli" extensions list
"$cli" service reload
response=$("$cli" instance create survival 1.22.7 './instance data')
IFS=$'\t' read -r game directory <<< "$response"
test "$directory" = "$PWD/instance data" && test -f "$directory/serverconfig.json"
mkdir -p other
echo '{}' > other/serverconfig.json
"$cli" instance import ./other 1.22.7
printf '2026-12-05 10:00:00 [Server Notification] selected-instance\n' > "$directory/Logs/server-main.log"
mkdir -p other/Logs
echo 'another-instance' > other/Logs/server-main.log
test "$("$cli" logs survival 1)" = '2026-12-05 10:00:00 [Server Notification] selected-instance'
echo '{"type":"code","modid":"clitest","name":"CLI fixture","version":"1.0.0"}' > modinfo.json
zip -q fixture.zip modinfo.json
"$cli" mods import "$game" ./fixture.zip
"$cli" mods disable "$game" clitest 1.0.0
"$cli" mods list "$game" | grep -F $'clitest\t1.0.0\tdisabled'
"$cli" mods enable "$game" clitest 1.0.0
printf 'test save\n' > "$directory/Saves/default.vcdbs"
"$cli" saves list "$game" | grep -F default.vcdbs
backup=$("$cli" backup "$game")
cmp "$backup" "$directory/Saves/default.vcdbs"
"$cli" instance autostart survival on
test -f "$LAUNCHERGO_WORKSPACE/.launchergo-cli/preferences.json"
test ! -e "$XDG_DATA_HOME/LauncherGo/launcher-preferences.json"
test -z "$("$cli" --workspace "$root/second" instance list)"
"$cli" --runtime invalid instance start "$game"  # the game's own runtimeconfig takes precedence
game_pid() { "$cli" instance status "$game" | sed -nE 's/.*running[[:space:]]+PID=([0-9]+).*/\1/p'; }
pid=$(game_pid)
test -n "$pid" && kill -0 "$pid"
"$cli" instance command "$game" /list
wait_log /list

agent_port=$(python3 -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1",0)); print(s.getsockname()[1]); s.close()')
"$cli" agent start 127.0.0.1 "$agent_port" manage | grep -F running
(umask 077; "$cli" agent key >"$root/agent-key")
agent_request() {
    python3 - "$root/agent-key" "$agent_port" "$game" "$1" <<'PY'
import hashlib, hmac, http.client, json, ssl, sys
keyfile, port, instance, operation = sys.argv[1:]
prefix, fingerprint, token = open(keyfile).read().strip().split(".")
context = ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
context.check_hostname = False
context.verify_mode = ssl.CERT_NONE
conn = http.client.HTTPSConnection("127.0.0.1", int(port), context=context, timeout=15)
conn.connect()
assert prefix == "LG1" and hmac.compare_digest(hashlib.sha256(conn.sock.getpeercert(binary_form=True)).hexdigest().upper(), fingerprint)
headers = {"Authorization": "Bearer " + token, "Content-Type": "application/json"}
if operation == "command":
    conn.request("POST", "/agent/v1/instances/" + instance + "/action", json.dumps({"action":"command","command":"/from-agent"}), headers)
else:
    conn.request("GET", "/agent/v1/host", headers=headers)
response = conn.getresponse()
assert response.status == 200, response.status
data = json.load(response)
if operation == "host":
    assert data["protocol"] == 1 and any(p["id"] == instance and p["running"] for p in data["instances"])
conn.close()
PY
}
agent_request host
agent_request command
wait_log /from-agent

# Use a stand-in for frpc so state and process identity can be tested without a public tunnel.
tunnel=$(cat /proc/sys/kernel/random/uuid)
printf '[{"id":"%s","name":"test","executablePath":"/usr/bin/sleep","arguments":"300"}]' "$tunnel" > "$LAUNCHERGO_WORKSPACE/.runtime/frp/profiles.json"
"$cli" frp start "$tunnel" | grep -F running
frp_state="$LAUNCHERGO_WORKSPACE/.runtime/frp/processes/${tunnel//-/}/process.json"
frp_pid=$(python3 -c 'import json,sys; print(json.load(open(sys.argv[1]))["processId"])' "$frp_state")
stop_manager
kill -0 "$pid" "$frp_pid"
expect_code 3 "$cli" service status
test "$(game_pid)" = "$pid"
start_manager
test "$(game_pid)" = "$pid" && kill -0 "$frp_pid"
agent_request host
"$cli" agent stop | grep -F stopped
test "$("$cli" mcp status)" = running
"$cli" mcp stop
"$cli" frp list | grep -F $'test\trunning'
stop_manager
"$cli" frp stop "$tunnel"
start_manager
"$cli" frp list | grep -F $'test\tstopped'
tunnel=
clients=()
for i in 1 2 3 4; do "$cli" service status >"$root/client$i" & clients+=("$!"); done
for client in "${clients[@]}"; do wait "$client"; done
"$cli" instance command "$game" /after-restart
wait_log /after-restart
write_mod_version() {
    python3 - "$directory/Mods/fixture.zip" "$1" <<'PY'
import json, os, sys, zipfile
path, version = sys.argv[1:]
with zipfile.ZipFile(path + ".tmp", "w") as archive:
    archive.writestr("modinfo.json", json.dumps({"modid": "clitest", "version": version}))
os.replace(path + ".tmp", path)
PY
}
# The manager reattached to the original game. Only the game restarting creates a new interval.
write_mod_version 1.1.0
"$cli" instance command "$game" /fixture-crash
for ((i=0; i<80; i++)); do
    restarted=$(game_pid) || true
    [[ -z $restarted || $restarted == "$pid" ]] || break
    sleep .2
done
test -n "$restarted" && test "$restarted" != "$pid"
"$cli" instance command "$game" /after-crash
wait_log /after-crash
"$cli" instance autostart survival off
"$cli" instance stop "$game"
"$cli" instance status "$game" | grep -F $'\tstopped\t'
write_mod_version 1.0.0
rm -- "$LAUNCHERGO_WORKSPACE/servers/installed/1.22.7/VintagestoryServer.runtimeconfig.json"
expect_code 1 "$cli" instance start "$game" </dev/null
grep -Fq -- '--runtime VERSION' "$root/reply"
runtime=$(dotnet --list-runtimes | awk '$1=="Microsoft.NETCore.App" && $2 ~ /^11\./ { print $2; exit }')
test -n "$runtime"
printf '%s\n' "$runtime" | script -qec "launchergo-cli instance start $game" /dev/null > "$root/interactive"
grep -Fq 'Version or number' "$root/interactive"
"$cli" instance stop "$game"
python3 - "$directory/.launchergo/mod-history.sqlite3" <<'PY'
import json, sqlite3, sys
with sqlite3.connect("file:" + sys.argv[1] + "?mode=ro", uri=True) as db:
    rows = db.execute("SELECT mods FROM periods JOIN manifests USING(hash) ORDER BY periods.id")
    versions = [next(m["Version"] for m in json.loads(mods) if m["ModId"] == "clitest") for mods, in rows]
    assert versions == ["1.0.0", "1.1.0", "1.0.0"], versions
    assert db.execute("SELECT count(*) FROM manifests").fetchone() == (2,)
PY
game=
stop_manager
expect_code 3 "$cli" service status
echo "PASS Linux CLI ($mode): runtime selection, IPC, mod history on crash restart, backups, relay and tunnel handoff"
