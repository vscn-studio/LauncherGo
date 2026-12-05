#!/bin/sh
set -eu
entry=$(readlink -f "$0")
app_dir=$(dirname "$entry")
case ${entry##*/} in
    launchergo-cli) host="$app_dir/LauncherGo.Cli.bin" ;;
    *) host="$app_dir/LauncherGo.App.bin" ;;
esac
runtime_root=
sdk_root=
diagnostics=
status=

check_root() {
    if diagnostics=$(DOTNET_ROOT_X64="$1" DOTNET_ROOT="$1" "$host" --check-runtime 2>&1); then
        runtime_root=$1
    else
        status=$?
    fi
}

inspect_root() {
    [ -x "$1/dotnet" ] || return 0
    if [ -z "$sdk_root" ]; then
        for sdk in "$1"/sdk/11.0.*; do
            case ${sdk##*/} in *-*) continue ;; esac
            if [ -f "$sdk/dotnet.dll" ]; then
                sdk_root=$1
                break
            fi
        done
    fi
    if [ -z "$runtime_root" ] && [ -z "$override" ]; then check_root "$1"; fi
}

# Explicit roots retain the host's environment-variable precedence. All child
# apphosts inherit the selected installation, including ServerHost.
override=${DOTNET_ROOT_X64:-${DOTNET_ROOT:-}}
if [ -n "$override" ]; then
    check_root "$override"
    inspect_root "$override"
fi

# Snap aliases resolve to snap, so probe the mounted .NET installation as well.
if dotnet_command=$(command -v dotnet) && dotnet_command=$(readlink -f "$dotnet_command"); then
    case $dotnet_command in */dotnet) inspect_root "${dotnet_command%/*}" ;; esac
fi
for location in /etc/dotnet/install_location_x64 /etc/dotnet/install_location; do
    if [ -r "$location" ]; then
        IFS= read -r installed_root < "$location" || true
        if [ -n "$installed_root" ]; then inspect_root "$installed_root"; fi
    fi
done
for root in /usr/share/dotnet /usr/lib/dotnet /usr/lib64/dotnet /opt/dotnet /usr/local/share/dotnet; do
    inspect_root "$root"
done
if [ -n "${HOME:-}" ]; then inspect_root "$HOME/.dotnet"; fi
inspect_root /var/snap/dotnet/common/dotnet
for mount in /snap /var/lib/snapd/snap; do
    for snap in aspnetcore-runtime-110 dotnet-sdk-110 dotnet-runtime-110; do
        inspect_root "$mount/$snap/current/usr/lib/dotnet"
    done
    inspect_root "$mount/dotnet-sdk/current"
done
if [ -n "$runtime_root" ]; then
    export DOTNET_ROOT_X64="$runtime_root" DOTNET_ROOT="$runtime_root"
    if [ -n "$sdk_root" ]; then
        export PATH="$sdk_root:$PATH"
    elif ! command -v dotnet >/dev/null 2>&1; then
        export PATH="$runtime_root:$PATH"
    fi
    exec "$host" "$@"
fi

if [ -z "$status" ]; then
    if diagnostics=$("$host" --check-runtime 2>&1); then exec "$host" "$@"; else status=$?; fi
fi

printf '%s\n' "$diagnostics" >&2
# Unix exposes the low byte of the .NET host's missing hostfxr, missing
# framework and incompatible framework exit codes.
case $status in 131|150|156) ;; *) exit "$status" ;; esac

url='https://dotnet.microsoft.com/download/dotnet/11.0'
title='LauncherGo | .NET 11'
case ${LC_ALL:-${LC_MESSAGES:-${LANG:-}}} in
    zh*)
        message='请安装 Linux x64 的 .NET 11 和 ASP.NET Core 11 运行时，然后重新打开 LauncherGo。
APT：sudo apt install aspnetcore-runtime-11.0
Snap：sudo snap install aspnetcore-runtime-110
Arch Linux：paru -S aspnet-runtime-bin'
        download='打开下载页'
        close='关闭' ;;
    *)
        message='Install the Linux x64 .NET 11 and ASP.NET Core 11 runtimes, then reopen LauncherGo.
APT: sudo apt install aspnetcore-runtime-11.0
Snap: sudo snap install aspnetcore-runtime-110
Arch Linux: paru -S aspnet-runtime-bin'
        download='Open download page'
        close='Close' ;;
esac
message=$(printf '%s\n\n%s' "$message" "$url")
printf '%s\n' "$message" >&2
if [ "${entry##*/}" != launchergo-cli ] && [ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]; then
    open_page=false
    if command -v zenity >/dev/null 2>&1; then
        if zenity --question --no-markup --title="$title" --text="$message" --ok-label="$download" --cancel-label="$close"; then open_page=true; fi
    elif command -v kdialog >/dev/null 2>&1; then
        if kdialog --title "$title" --yes-label "$download" --no-label "$close" --yesno "$message"; then open_page=true; fi
    elif command -v xmessage >/dev/null 2>&1; then
        if xmessage -center -title "$title" -buttons "$download:0,$close:1" -default "$close" "$message"; then open_page=true; fi
    fi
    if [ "$open_page" = true ]; then xdg-open "$url" >/dev/null 2>&1 || true; fi
fi
exit "$status"
