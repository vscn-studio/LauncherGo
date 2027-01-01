# LauncherGo

<p align="center">
  <a href="./README.md">简体中文</a> |
  <strong>English</strong>
</p>

<p align="center">
  <a href="https://github.com/vscn-studio/LauncherGo/releases"><img alt="GitHub Release" src="https://img.shields.io/github/v/release/vscn-studio/LauncherGo?include_prereleases&amp;sort=semver"></a>
  <a href="https://github.com/vscn-studio/LauncherGo/releases"><img alt="Total Downloads" src="https://img.shields.io/github/downloads/vscn-studio/LauncherGo/total?logo=github&amp;label=downloads"></a>
  <a href="https://github.com/vscn-studio/LauncherGo/stargazers"><img alt="GitHub Stars" src="https://img.shields.io/github/stars/vscn-studio/LauncherGo?logo=github&amp;style=flat"></a>
  <a href="https://github.com/vscn-studio/LauncherGo/actions/workflows/windows-packages.yml"><img alt="Windows Build" src="https://github.com/vscn-studio/LauncherGo/actions/workflows/windows-packages.yml/badge.svg?branch=3.0.0"></a>
  <a href="./LICENSE"><img alt="License" src="https://img.shields.io/github/license/vscn-studio/LauncherGo"></a>
  <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet&amp;logoColor=white">
  <img alt="Avalonia 12" src="https://img.shields.io/badge/Avalonia-12.2.0-8B44AC">
</p>

<p align="center">
  <strong>The third-generation Vintage Story server launcher</strong><br/>
  <span>Developed and maintained by Vintage Story CN Studio (VSCN)</span>
</p>

## Overview

[Project website and documentation](https://vscn-studio.github.io/LauncherGo/) · [Release notes in Chinese and English](https://vscn-studio.github.io/LauncherGo/releases/)

LauncherGo 3.0 helps Vintage Story server administrators manage server versions, multiple independent instances, saves, mods, logs, and scheduled tasks. Official releases target Windows x64 and Linux x64. Instances using the same server version can share its server files while keeping separate data directories.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/images/instances-dark.png">
  <img src="./docs/images/instances-light.png" alt="LauncherGo 3.0.0 instance list with three example servers, status indicators, ports and row actions">
</picture>

The dot beside each instance name shows its state. The chart button in its action column opens that server's report. The screenshots show example profiles in the Chinese interface. [Light theme](./docs/images/instances-light.png) · [Dark theme](./docs/images/instances-dark.png)

## Download and Install

[Download a release](https://github.com/vscn-studio/LauncherGo/releases) · [3.0.4 release notes](./docs/releases/v3.0.4.en-US.md) · [3.0.3 release notes](./docs/releases/v3.0.3.en-US.md) · [3.0.2 release notes](./docs/releases/v3.0.2.en-US.md)

- **Online installer** `LauncherGo-Setup-<version>-win-x64.exe` checks for the .NET 11 and ASP.NET Core 11 runtimes and installs them when needed.
- **Portable package** `LauncherGo-portable-<version>-win-x64.zip` uses the system x64 .NET 11 and ASP.NET Core 11 runtimes for both the launcher and ServerHost. Extract the whole archive and run `LauncherGo.App.exe`. If a runtime is missing, a dialog links to its download.

- **Linux x64 CLI** ships separately as a Debian package and a portable archive. Manage instances, mods, logs and backups over SSH, and run schedules and extensions with the systemd user service. [CLI installation and service management](./docs/linux-cli.md#english)
- **Linux desktop** ships as `launchergo_<version>_amd64.deb` and `LauncherGo-portable-<version>-linux-x64.tar.gz`. Download either format. Both use the system x64 .NET 11 and ASP.NET Core 11 runtimes. On Debian or Ubuntu, run `sudo apt install ./launchergo_3.0.3_amd64.deb`, then launch `launchergo` or open the application menu. For the portable build, extract the archive and run `./LauncherGo.App` inside it. [Linux packaging](./docs/linux-packaging.md#english)
- **Linux runtimes** can be installed through APT, Snap or paru. Run `sudo snap install aspnetcore-runtime-110` to use the Snap runtime with either LauncherGo package. On Arch Linux, run `paru -S aspnet-runtime-bin` and use the portable build. [Runtime and optional SDK installation](./docs/linux-packaging.md#install-net-11)

> [!WARNING]
> Before upgrading from 2.x, stop your services and back up the workspace, external instance directories and launcher preferences. For a 2.x small-package installation, download the full 3.0.3 installer or portable archive. [Upgrade and rollback steps](#upgrade-2x)

### Create your first server

On first launch, choose your language and appearance, then use the default folder or open an existing workspace. Change it later under **Settings → Server instances**. **Settings → General → Reset launcher settings** restores preferences such as language, appearance, startup and integrations and reopens setup after you confirm the workspace. Servers, saves, installed extensions and their settings stay in their original folders.

1. Download the server for your platform during setup or later under **Versions**. You can also import `vs_server_win-x64_<version>.zip` on Windows or `vs_server_linux-x64_<version>.tar.gz` on Linux.
2. Open **Instances**, create a profile, choose a name and server version, and confirm deployment of Server Bridge. This mod runs on the server. Players can connect with their existing clients.
3. Configure the server from the instance row, then start it from the instance list.
4. Open its console to follow output and send server commands.

### Stratum servers

The **Vanilla** and **Stratum** tabs in **Versions** show downloads for your platform. The Stratum table lists stable releases, prereleases and installed builds. You can also import a ZIP, release folder or official source checkout. Check download progress on the action button or in **Notifications**. In the instance action column, open **Instance settings** to rename an instance or change its build while stopped. Switching engines requires the same Vintage Story base version. **Configuration** covers gameplay, protection, performance, command access and roles. **Stratum operations** opens live metrics, diagnostics, chunk pregeneration and the audit log. [Engine comparison and operator guide](./docs/stratum.md)

To import an existing server, prepare the matching server version and choose **Import server directory**. Select the directory containing `serverconfig.json` and verify the version shown in the instance list before starting it.

## Features

| Area | Features |
| --- | --- |
| Versions and instances | Search, download, or import server packages; create, import, sort, and control multiple instances. |
| Console and configuration | Follow live output, send commands, manage command shortcuts and log filters, and edit server, network, or world settings. |
| Saves and mods | Manage saves, backups, and compression; install mods, inspect dependency issues, edit mod configuration, and check for updates. |
| Logs and scheduled tasks | Search logs across instances; schedule server control, backups, broadcasts, commands, and log exports. Review task history. |
| Players | Review player records and related logs across instances; manage access by UID and remove player data while associated servers are stopped. |
| Network and integrations | Manage FRP and EasyTier services, the MCP server, and Webhook/SMTP notifications. |
| Extensions | Install from Git or a local directory, enable, disable, restart, or uninstall extensions, and view their logs and custom pages. |
| Settings | Configure the workspace, downloads, language, theme, startup behavior, updates, and troubleshooting options. |

### Save editor

Open the pencil action in an instance’s **Saves** table to inspect the SQLite database, edit players and world settings, find chunks and materials, compare worlds or preview repairs. **Create editing copy** starts a versioned session. **Save as new world** exports a separate `.vcdbs`. The instance keeps backups and revisions under `Backups/SaveEditor/`. [Save editor guide and command reference (Chinese)](docs/save-editor.md)

### Server reports

The **Players online**, **Average TPS** and **Memory** cards show the last two minutes of activity. Click the sparkline on the right of a card to open its live chart. The player and TPS panels also show current readings per instance. The TPS average includes only instances that reported a valid reading. Memory is the sum of the working sets of the launcher and all running instances. The table below the chart shows each process's PID, working set and share of the total. The total displays “—” while any instance's memory reading is missing.

1. Open **Server Bridge** in the instance settings and enable performance information. Start the instance and open **Server report** using the chart button in its row.
2. Choose **Collect health report** to inspect TPS, tick times, CPU, memory, GC, chunks, entities and traffic. Use **Overview**, **Tick health**, **Timeline** and **Worst moments** to find when a slowdown occurred.
3. To see which threads, methods and mods appeared in samples, set a duration of 1–300 seconds and choose **Run profiler**. Expand stacks in **Profiler** and inspect attributed samples and loaded mods in **Mods**.
4. Reports are saved under the instance's `Logs/lithosprobe-*.json.gz`. Saved reports remain available after shutdown. **Open report file** also reads JSON and GZip reports from another machine. Server Bridge incorporates LithosProbe by imtsubaki (tsu). [Mod notes and attribution](./LauncherGo.Services/EmbeddedMods/serverbridge/README.txt)

### Extension library

Open **Extensions → Extension library → Available** to install from the online catalog, or import a Git repository or local folder containing `manifest.json`. Catalog and Git installs require Git. Building a source extension also requires the .NET 11 SDK. Enable an extension under **Installed** to open its pages in the secondary sidebar. You can stop, restart or uninstall it and review its logs.

| Official extension | What it provides |
| --- | --- |
| ServerAuth | Authentication mod deployment, player authentication, Discourse and OAuth2/OIDC. |
| QQ Bot | Configure OneBot connections, groups and AI per instance. Supports group Q&A, semantic ModDB search, scheduled posts and incoming webhooks. Administrators can use `/ai` with MCP to search logs, manage instances and saves, and compare mod versions. Available tools depend on administrator permissions and group bindings. |
| Server Map | Per-instance web maps, map mod deployment, rendering progress and cache management. |
| TCP Gateway | Multi-backend routing, health checks, player transfers and maintenance draining. |
| MVL Modpack | Publish a `modpack.json` import link for MVL with a separate switch and port for each instance. |

Extensions run in the launcher process. Install code from trusted sources. Network hooks can deliver the bridge and extension events available to an instance over HTTP or SMTP. [Extension development guide](./docs/extensions.en-US.md) · [Official extension sources](./plugins)

## Data and Runtime

The default workspace is `%LOCALAPPDATA%\LauncherGo` on Windows and `~/.local/share/LauncherGo` on Linux (honoring `XDG_DATA_HOME`). You can change it in Settings. `servers` stores server packages, `servers\installed` stores extracted server files, and `profiles\profiles.json` records profiles and their data directories. Instance logs are under each profile's `Logs` directory. Backups are stored in `Backups` or the configured compression directory.

Set **Instance settings → Security and maintenance → Log archive days** for each instance. The default of `0` keeps all archives indefinitely, so monitor available disk space. With a positive value, LauncherGo checks `Logs/Archive` before startup and hourly while the server runs. Each session expires as a group after the specified number of days since its last log write. Choose **Load earlier entries** in the log browser to page through archived sessions.

Each server runs in the separate `LauncherGo.ServerHost` process. Servers can continue running after the desktop window closes, and LauncherGo reconnects when reopened. Scheduled tasks are managed by the desktop application. Enable **Minimize to tray on close** to keep them running after closing the window.

Under **Edit scheduled tasks → Server power**, enable **Stop when empty** and set the delay in minutes (default 30). This works independently of time windows. The timer starts when the server is ready and empty, and resets whenever a player joins. The scheduler checks once a minute, runs any configured pre-shutdown backup and log export, then checks again for players before stopping. If time windows are enabled, automatic startup resumes at the next start window. You can still start the server manually.

The game uses the installed x64 .NET frameworks and roll-forward policy declared in its own `runtimeconfig.json`. Vintage Story 1.22.7, for example, requires .NET 10 by default. When the file is missing, choose an installed runtime for that launch. Background crash restarts reuse your choice. Installed extensions live in `extensions/<id>/` under the workspace. Uninstalling preserves their settings in `extensions/data/<id>/`. [Windows packaging and runtime details](./docs/windows-packaging.md)

<a id="upgrade-2x"></a>

## Upgrade from 2.x or roll back

1. **Stop 2.x and back up.** Record the workspace, server versions and instance data paths. Temporarily turn off automatic server, bot and network startup. Gracefully stop each server and wait for its world to save. Stop map and gateway workers, then quit the launcher in the system tray. Back up the entire workspace, external instance directories, custom databases and `%LOCALAPPDATA%\LauncherGo\launcher-preferences.json`. Keep these backups private because they can contain credentials.
2. **Install 3.0.3.** Extract the portable release into a new program directory. On first launch, verify the workspace in Settings and check the instance versions, paths, saves and ports. Run only one launcher version against a given data directory at a time.
3. **Review migrated settings.** On detecting 2.x preferences, LauncherGo saves the original beside them as `launcher-preferences.json.v2.bak`. Profile IDs, default profiles and common settings carry over. Bot and gateway settings are imported into `extensions/data/qqbot/settings.json` and `extensions/data/gateway/settings.json`. Existing extension settings take precedence. QQ bindings use the original database. FRP imports the old launch profiles on first use. Install and enable the relevant extensions for QQ, gateway, maps or authentication. Review any integrations that relied on a legacy Open API listener or its automatic startup.
4. **Start one instance first.** Bridge preflight recognizes both Command Bridge and Server Bridge from 2.x and identifies instances requiring installation, repair or re-enabling. Superseded copies go to the instance's `Backups/serverbridge/`. Confirm that the world finishes loading, collect a health report and check players, mods, maps and bot connections. Test third-party mods that use older Harmony or other native patches with .NET 11 on a copy of the world before restoring automation.
5. **To roll back**, stop 3.x and its services gracefully, keep a copy of any new data you wish to retain, then restore the workspace, external instance files and launcher preferences from the same pre-upgrade backup. Start the original 2.x launcher and server version. The preferences backup by itself covers only launcher settings.

[3.0.0 release notes](./docs/releases/v3.0.0.en-US.md) · [Full changelog](./CHANGELOG.md)

## Project Structure

| Project | Responsibility |
| --- | --- |
| `LauncherGo.App` | Application entry point, dependency injection, tray, and global resources |
| `LauncherGo.ServerHost` | Background server process and named-pipe control channel |
| `LauncherGo.Ui` | Main window, management pages, and log browser |
| `LauncherGo.Services` | Server, network, extension, and application services |
| `LauncherGo.PluginSdk` | Extension manifest, lifecycle, and host APIs |
| `LauncherGo.Abstractions` / `LauncherGo.Domains` | Service contracts, domain models, and data structures |
| `LauncherGo.Tests` | Automated tests |
| `docs` | GitHub Pages site and Markdown guides, with VitePress configuration in `docs/.vitepress/` |
| `installer` / `packaging` / `scripts` / `.github/workflows` | Windows and Linux packaging and release automation |

## Development

The documentation site uses Node.js 24. From the repository root, run `npm ci --prefix docs` to install dependencies and `npm --prefix docs run dev` to preview it locally. Run `npm --prefix docs run build` to generate the static site in `docs/.vitepress/dist/`. GitHub Actions deploys documentation changes pushed to `3.0.0` to Pages.

Development requires the .NET 11 SDK. Official packaging targets are Windows x64 and Linux x64. Run the following PowerShell commands from the repository root.

### Run Locally

```powershell
dotnet restore .\LauncherGo.App\LauncherGo.App.csproj
dotnet run --project .\LauncherGo.App\LauncherGo.App.csproj
```

### Hot Reload

When you save a supported C# edit, `dotnet watch` applies it to the running desktop app. Press `Ctrl+C` to end the session.

```powershell
dotnet watch run --project .\LauncherGo.App\LauncherGo.App.csproj
```

If the build reports a locked assembly, exit the running `LauncherGo.App` development instance and rerun the command.

### Build and Test

To build the desktop app and its dependencies, run the following command.

```powershell
dotnet build .\LauncherGo.App\LauncherGo.App.csproj -c Release
```

To build the full solution and run the tests against that build, use the following commands.

```powershell
dotnet restore .\LauncherGo.slnx
dotnet build .\LauncherGo.slnx -c Release
dotnet test .\LauncherGo.Tests\LauncherGo.Tests.csproj -c Release --no-build
```

You can also run `dotnet test .\LauncherGo.slnx -c Release` on its own to build and test in one step.

### Build the ServerAuth Mod

Replace the example path with your Vintage Story installation directory. The project reads `VintagestoryAPI.dll` and `VintagestoryLib.dll` from that directory, along with `Lib\protobuf-net.dll` and `Mods\VSSurvivalMod.dll`.

```powershell
$env:VINTAGE_STORY = 'C:\Games\VintageStory'
dotnet build .\LauncherGo.Services\EmbeddedMods\LauncherGoAuthMod\LauncherGoAuthMod.csproj -c Release
```

After editing an instance’s `ModConfig/serverauth.json` manually, run `/serverauth reload` in the server console to reload its authentication settings. [ServerAuth configuration guide](./docs/serverauth-oauth2.md)

The same `VINTAGE_STORY` directory can be used to compile Server Bridge. The mod targets the game's API framework and runs inside the game process on its selected runtime. To test a changed mod, replace the DLL in `LauncherGo.Services/EmbeddedMods/serverbridge/`, rebuild the desktop app and deploy it to a test instance.

```powershell
dotnet build .\LauncherGo.Services\EmbeddedMods\LauncherGoServerBridgeMod\LauncherGoServerBridgeMod.csproj -c Release
```

### Package individual game mods

Run `./scripts/package-mods.ps1` from the repository root with PowerShell 7 to create separate ZIP files for ServerAuth, Server Bridge, Gateway Redirect and Server Map in `artifacts/release-mods/`. The **Publish Release** workflow uploads all four files as assets on [GitHub Releases](https://github.com/vscn-studio/LauncherGo/releases).

### Publish both Linux x64 packages

On x86_64 Linux with the .NET 11 SDK, Bash, GNU tar and `dpkg-deb`, run the following from the repository root. Both release files are written to `artifacts/linux/`.

```bash
bash scripts/package-linux.sh
```

### Build the Windows x64 installer and portable ZIP

Run this command from the repository root with PowerShell 7, the .NET 11 SDK and Inno Setup 6. The installer and portable ZIP are written to `artifacts/installer/` and `artifacts/portable/`. [Windows packaging](docs/windows-packaging.md)

```powershell
./scripts/package-windows.ps1 -Version 3.0.4
```

## License and Notices

The original code of LauncherGo and its official extensions is licensed under MIT. Each extension includes its own `LICENSE`. Debian packages install copyright notices, licenses and source references in `/usr/share/doc/launchergo/copyright`. [Project license](./LICENSE) · [Copyright notice](./NOTICE) · [Component inventory and sources](./THIRD-PARTY-NOTICES.md) · [Third-party license texts](./THIRD-PARTY-LICENSES)

Copyright `Copyright (c) 2026 HansJack`. The project is maintained by HansJack, a member of VSCN-Studio.
