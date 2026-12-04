#!/usr/bin/env bash
set -euo pipefail

package=$(realpath "${1:?expected extracted Linux package}")
installed=$(realpath "${2:?expected .NET 11 SDK directory}")
# Expose the runner's native libraries, but only the .NET roots in each case.
sandbox=(bwrap --clearenv --setenv PATH /usr/bin:/bin --setenv HOME /tmp
    --dev /dev --proc /proc --tmpfs /tmp --ro-bind /usr/bin /usr/bin --symlink usr/bin /bin
    --ro-bind /usr/lib/x86_64-linux-gnu /usr/lib/x86_64-linux-gnu --symlink usr/lib /lib
    --ro-bind /usr/lib64 /lib64 --ro-bind "$package" /app)

snap_root=/snap/aspnetcore-runtime-110/current/usr/lib/dotnet
for root in /usr/share/dotnet "$snap_root" /var/lib/snapd/snap/aspnetcore-runtime-110/current/usr/lib/dotnet \
    /var/snap/dotnet/common/dotnet; do
    "${sandbox[@]}" --ro-bind "$installed" "$root" --tmpfs "$root/sdk" /app/LauncherGo.App --check-runtime
done

# Give PATH a Core-only installation, the launcher a complete runtime, and
# extensions a separate SDK. Exercise the real apphost probe and ServerHost.
probe=$(mktemp -d)
trap 'rm -rf -- "$probe"' EXIT
cp "$package/LauncherGo.App" "$probe/"
cat > "$probe/LauncherGo.App.bin" <<'PROBE'
#!/bin/sh
set -eu
if [ "$1" = --check-runtime ]; then exec /app/LauncherGo.App.bin "$@"; fi
test "$DOTNET_ROOT_X64" = "$1"
test "$DOTNET_ROOT" = "$1"
test "$(command -v dotnet)" = "$2/dotnet"
dotnet --list-sdks | grep '^11\.0\.'
# The managed ServerHost rejects a launch without relay arguments with code 1.
status=0
/app/LauncherGo.ServerHost || status=$?
test "$status" = 1
PROBE
chmod 755 "$probe/LauncherGo.App.bin"
sdk_root=/snap/dotnet-sdk-110/current/usr/lib/dotnet
"${sandbox[@]}" --ro-bind "$installed" /old-dotnet --tmpfs /old-dotnet/sdk \
    --tmpfs /old-dotnet/shared/Microsoft.AspNetCore.App --setenv PATH /old-dotnet:/usr/bin:/bin \
    --ro-bind "$installed" "$snap_root" --tmpfs "$snap_root/sdk" \
    --ro-bind "$installed" "$sdk_root" --ro-bind "$probe" /probe \
    /probe/LauncherGo.App "$snap_root" "$sdk_root"
