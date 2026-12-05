#!/usr/bin/env bash
set -euo pipefail
umask 022

repo=$(cd "$(dirname "$0")/.." && pwd)
edition=${3:-desktop}
case $edition in
    desktop) package=launchergo; project=LauncherGo.App; entry=LauncherGo.App; prefix=LauncherGo-portable; destination=linux ;;
    cli) package=launchergo-cli; project=LauncherGo.Cli; entry=launchergo-cli; prefix=LauncherGo-cli; destination=linux-cli ;;
    *) echo "Unknown Linux edition: $edition" >&2; exit 1 ;;
esac
version=${1:-$(dotnet msbuild "$repo/LauncherGo.App/LauncherGo.App.csproj" -nologo -getProperty:Version)}
version=${version#v}
if [[ ! $version =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z]+([.-][0-9A-Za-z]+)*)?$ ]]; then
    echo "Invalid release version: $version" >&2
    exit 1
fi
if [[ $(uname -sm) != 'Linux x86_64' ]]; then
    echo 'Build Linux x64 packages on an x86_64 Linux host.' >&2
    exit 1
fi
output=${2:-"$repo/artifacts/$destination"}
mkdir -p "$output"
output=$(cd "$output" && pwd)
stage=$(mktemp -d)
trap 'rm -rf -- "$stage"' EXIT
deb="$stage/deb"
payload="$deb/opt/$package"
mkdir -p "$payload"
dotnet publish "$repo/$project/$project.csproj" -c Release -r linux-x64 --self-contained false \
    -p:LauncherGoVersion="$version" -p:DebugType=None -p:DebugSymbols=false \
    -p:StripPublishSymbols=true -o "$payload"

for host in "$project" LauncherGo.ServerHost; do test -s "$payload/$host"; chmod 755 "$payload/$host"; done
mv "$payload/$project" "$payload/$project.bin"
install -m 755 "$repo/packaging/linux/launchergo.sh" "$payload/$entry"
dotnet_root=$(dotnet msbuild "$repo/$project/$project.csproj" -getProperty:NetCoreRoot)
install -m 644 "$dotnet_root/LICENSE.txt" "$dotnet_root/ThirdPartyNotices.txt" "$payload/"
for sdk in LauncherGo.PluginSdk LauncherGo.Abstractions LauncherGo.Domains; do
    test -s "$payload/extensions/packages/$sdk.3.0.0.nupkg"
done
for file in EmbeddedMods/serverbridge/serverbridge.dll EmbeddedMods/launchergoauth/serverauth.dll THIRD-PARTY-NOTICES.md; do
    test -s "$payload/$file"
done

name="$prefix-$version-linux-x64"
if [[ $edition == cli ]]; then
    chmod 755 "$payload/launchergo-child.sh"
    install -m 644 "$repo/packaging/linux/launchergo-cli.service" "$repo/docs/linux-cli.md" "$repo/docs/linux-packaging.md" "$payload/"
fi
printf 'LinuxPortable\n' > "$payload/launchergo-package-kind.txt"
tar -C "$payload" --transform "s,^\.,$name," --owner=0 --group=0 -czf "$stage/$name.tar.gz" .
printf 'LinuxDebian\n' > "$payload/launchergo-package-kind.txt"

deb_version=${version/-/\~}
install -d "$deb/DEBIAN" "$deb/usr/bin"
ln -s "/opt/$package/$entry" "$deb/usr/bin/$package"
depends='libc6 (>= 2.35), libgcc-s1, libstdc++6, libicu70 | libicu72 | libicu74 | libicu76 | libicu78, libssl3 | libssl3t64, zlib1g'
recommends=git
if [[ $edition == cli ]]; then
    install -Dm644 "$payload/launchergo-cli.service" "$deb/usr/lib/systemd/user/launchergo-cli.service"
    description='Manage Vintage Story instances, mods, backups and schedules from a terminal or systemd user service.'
else
    install -Dm644 "$repo/packaging/linux/launchergo.desktop" "$deb/usr/share/applications/launchergo.desktop"
    install -Dm644 "$repo/LauncherGo.App/Assets/app-icon.svg" "$deb/usr/share/icons/hicolor/scalable/apps/launchergo.svg"
    depends+=', libfontconfig1, libfreetype6, libx11-6, libxext6, libxrender1, libice6, libsm6, xdg-utils, fonts-dejavu-core, zenity | kdialog | x11-utils'
    recommends+=', fonts-droid-fallback'
    description='Manage server instances, mods, schedules and performance reports from the desktop.'
fi
copyright="$deb/usr/share/doc/$package/copyright"
install -Dm644 "$repo/packaging/linux/copyright" "$copyright"
(
    cd "$payload"
    for notice in LICENSE NOTICE THIRD-PARTY-NOTICES.md THIRD-PARTY-LICENSES/{nuget-packages,upstream-sources}.json \
        THIRD-PARTY-LICENSES/*.txt THIRD-PARTY-LICENSES/{packages,upstream}/*.txt \
        EmbeddedMods/serverbridge/{LithosProbe-LICENSE,Diagnostics-NOTICES}.txt LICENSE.txt ThirdPartyNotices.txt; do
        printf '\n\n===== %s =====\n\n' "$notice"
        cat "$notice"
    done
) >> "$copyright"
cat > "$deb/DEBIAN/control" <<EOF
Package: $package
Version: $deb_version
Architecture: amd64
Maintainer: VSCN Studio <vscn-studio@users.noreply.github.com>
Section: games
Priority: optional
Installed-Size: $(du -sk "$deb" | cut -f1)
Depends: $depends
Recommends: $recommends
Suggests: dotnet-runtime-11.0, aspnetcore-runtime-11.0
Homepage: https://github.com/vscn-studio/LauncherGo
Description: Vintage Story server manager
 $description
EOF
deb_name="${package}_${deb_version}_amd64.deb"
dpkg-deb --root-owner-group -Zgzip -z4 --build "$deb" "$stage/$deb_name"
mv -f "$stage/$name.tar.gz" "$stage/$deb_name" "$output/"
printf 'Packages written to %s\n' "$output"
