#!/bin/sh
set -eu
# Keep argv intact, including frpc arguments and paths containing shell metacharacters.
program=$LAUNCHERGO_CHILD_EXECUTABLE
if [ "$LAUNCHERGO_CHILD_STDIN" != pipe ]; then exec </dev/null; fi
unset LAUNCHERGO_CHILD_EXECUTABLE LAUNCHERGO_CHILD_STDIN
exec "$program" "$@" >/dev/null 2>&1
