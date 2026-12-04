Server Bridge 3.0.0

Author: VSCN-Studio
Copyright (C) 2026 HansJack, LauncherGo project owner (VSCN-Studio team)
License: MIT. See LICENSE.txt when this mod is distributed as a standalone
package, or the repository LICENSE file when distributed with LauncherGo.

LauncherGo deploys this required server-side mod when creating or starting
an instance. Its listener uses 127.0.0.1 and the per-instance token in
ModConfig/serverbridge.json. Configure shared information in LauncherGo.

Protocol version 2 supports authenticated queries, commands, and long-lived event subscriptions over NDJSON.

LithosProbe by imtsubaki (tsu) adds health monitoring, export, and sampling
through the original /probe commands. See LithosProbe-LICENSE.txt and
Diagnostics-NOTICES.txt for the incorporated code and dependencies.

Open the chart in the instance row to collect a health report or a 1–300
second thread profile. Reports are written to Logs/lithosprobe-*.json.gz
and can be opened after shutdown. Tick durations come from the game's
completed-tick work timer (millisecond resolution). Sleeping between
ticks is excluded. Thread stacks are collected on demand using EventPipe.
