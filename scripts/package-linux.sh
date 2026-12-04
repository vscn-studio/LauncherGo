#!/usr/bin/env bash
set -euo pipefail
umask 022

repo=$(cd "$(dirname "$0")/.." && pwd)
version=${1:-3.0.0}
version=${version#v}
if [[ ! $version =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z]+([.-][0-9A-Za-z]+)*)?$ ]]; then
    echo "Invalid release version: $version" >&2
    exit 1
fi
if [[ $(uname -sm) != 'Linux x86_64' ]]; then
    echo 'Build Linux x64 packages on an x86_64 Linux host.' >&2
    exit 1
fi
output=${2:-"$repo/artifacts/linux"}
mkdir -p "$output"
output=$(cd "$output" && pwd)
stage=$(mktemp -d)
trap 'rm -rf -- "$stage"' EXIT
payload="$stage/deb/opt/launchergo"
mkdir -p "$payload"
dotnet publish "$repo/LauncherGo.App/LauncherGo.App.csproj" -c Release -r linux-x64 --self-contained false \
    -p:Version="$version" -p:InformationalVersion="$version" -p:DebugType=None -p:DebugSymbols=false \
    -p:StripPublishSymbols=true -o "$payload"

dotnet_root=$(dirname "$(readlink -f "$(command -v dotnet)")")
runtime="$payload/game-runtime"
mkdir -p "$runtime/host/fxr" "$runtime/shared"
latest_patch() {
    find "$dotnet_root/$1" -mindepth 1 -maxdepth 1 -type d -printf '%f\n' |
        grep -Ex '11\.0\.[0-9]+' | sort -V | tail -1
}
fxr=$(latest_patch host/fxr)
cp -a "$dotnet_root/host/fxr/$fxr" "$runtime/host/fxr/"
for framework in Microsoft.NETCore.App Microsoft.AspNetCore.App; do
    patch=$(latest_patch "shared/$framework")
    mkdir -p "$runtime/shared/$framework"
    cp -a "$dotnet_root/shared/$framework/$patch" "$runtime/shared/$framework/"
done
install -m 755 "$dotnet_root/dotnet" "$runtime/dotnet"
install -m 644 "$dotnet_root/LICENSE.txt" "$dotnet_root/ThirdPartyNotices.txt" "$runtime/"
# Include the runtime notices alongside the app's own license and component inventory.
for host in LauncherGo.App LauncherGo.ServerHost; do test -s "$payload/$host"; chmod 755 "$payload/$host"; done
for sdk in LauncherGo.PluginSdk LauncherGo.Abstractions LauncherGo.Domains; do
    test -s "$payload/extensions/packages/$sdk.3.0.0.nupkg"
done
for file in EmbeddedMods/serverbridge/serverbridge.dll EmbeddedMods/launchergoauth/serverauth.dll THIRD-PARTY-NOTICES.md; do
    test -s "$payload/$file"
done
"$runtime/dotnet" --list-runtimes

name="LauncherGo-portable-$version-linux-x64"
printf 'LinuxPortable\n' > "$payload/launchergo-package-kind.txt"
tar -C "$payload" --transform "s,^\.,$name," --owner=0 --group=0 -czf "$stage/$name.tar.gz" .
printf 'LinuxDebian\n' > "$payload/launchergo-package-kind.txt"

deb_version=${version/-/~}
deb="$stage/deb"
install -d "$deb/DEBIAN" "$deb/usr/bin" "$deb/usr/share/applications" "$deb/usr/share/icons/hicolor/scalable/apps"
ln -s /opt/launchergo/LauncherGo.App "$deb/usr/bin/launchergo"
install -m 644 "$repo/packaging/linux/launchergo.desktop" "$deb/usr/share/applications/"
install -m 644 "$repo/LauncherGo.App/Assets/app-icon.svg" "$deb/usr/share/icons/hicolor/scalable/apps/launchergo.svg"
cat > "$deb/DEBIAN/control" <<EOF
Package: launchergo
Version: $deb_version
Architecture: amd64
Maintainer: VSCN Studio <vscn-studio@users.noreply.github.com>
Section: games
Priority: optional
Installed-Size: $(du -sk "$payload" | cut -f1)
Depends: libc6 (>= 2.35), libgcc-s1, libstdc++6, libicu70 | libicu72 | libicu74 | libicu76 | libicu78, libssl3 | libssl3t64, zlib1g, libfontconfig1, libfreetype6, libx11-6, libxext6, libxrender1, libice6, libsm6, xdg-utils, fonts-dejavu-core
Recommends: git, fonts-droid-fallback
Homepage: https://github.com/vscn-studio/LauncherGo
Description: Vintage Story server manager
 Manage server instances, mods, schedules and performance reports from the desktop.
EOF
deb_name="launchergo_${deb_version}_amd64.deb"
dpkg-deb --root-owner-group -Zgzip -z4 --build "$deb" "$stage/$deb_name"
mv -f "$stage/$name.tar.gz" "$stage/$deb_name" "$output/"
printf 'Packages written to %s\n' "$output"
