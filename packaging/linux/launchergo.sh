#!/bin/sh
set -eu
app_dir=$(dirname "$(readlink -f "$0")")
host="$app_dir/LauncherGo.App.bin"
if diagnostics=$("$host" --check-runtime 2>&1); then
    exec "$host" "$@"
else
    status=$?
fi

printf '%s\n' "$diagnostics" >&2
# Unix exposes the low byte of the .NET host's missing hostfxr, missing
# framework and incompatible framework exit codes.
case $status in 131|150|156) ;; *) exit "$status" ;; esac

url='https://dotnet.microsoft.com/download/dotnet/11.0'
title='LauncherGo | .NET 11'
case ${LC_ALL:-${LC_MESSAGES:-${LANG:-}}} in
    zh*)
        message='请安装 Linux x64 的 .NET 11 和 ASP.NET Core 11 运行时，然后重新打开 LauncherGo。'
        download='打开下载页'
        close='关闭' ;;
    *)
        message='Install the Linux x64 .NET 11 and ASP.NET Core 11 runtimes, then reopen LauncherGo.'
        download='Open download page'
        close='Close' ;;
esac
message=$(printf '%s\n\n%s' "$message" "$url")
printf '%s\n' "$message" >&2
if [ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]; then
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
