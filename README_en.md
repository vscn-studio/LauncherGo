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
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&amp;logoColor=white">
  <img alt="Avalonia 12" src="https://img.shields.io/badge/Avalonia-12.2.0-8B44AC">
</p>

<p align="center">
  <strong>The third-generation Vintage Story server launcher</strong><br/>
  <span>Developed and maintained by Vintage Story CN Studio (VSCN)</span>
</p>

## Overview

LauncherGo 3.0.0 helps Vintage Story server administrators manage server versions, multiple independent instances, saves, mods, logs, and scheduled tasks. Official releases target Windows x64. Instances using the same server version can share its server files while keeping separate data directories.

## Download and Install

[Download a release](https://github.com/vscn-studio/LauncherGo/releases)

- **Online installer** `LauncherGo-Setup-<version>-win-x64.exe` checks for the .NET 10 and ASP.NET Core 10 runtimes and installs them when needed.
- **Portable package** `LauncherGo-portable-<version>-win-x64.zip` includes the required runtimes. Extract it and run `LauncherGo.App.exe`.

To create a server:

1. Open **Versions** and download a Windows x64 server package, or import `vs_server_win-x64_<version>.zip`.
2. Open **Instances**, create a profile, enter a name, and select a server version.
3. Configure the server from the instance row, then start it from the instance list.
4. Open its console to follow output and send server commands.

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

The [extension development guide](./docs/extensions.md) covers the SDK, manifest, lifecycle, host APIs, and page conventions. Extensions run in the launcher process, so install extensions only from trusted sources.

The four reference extensions under `plugins/` are ServerAuth, QQ Bot, Server Map, and TCP Gateway, all at version 3.0.0. In the extension library, open **Available** to install from the catalog and **Installed** to manage extensions. You can also import from Git or a local directory containing `manifest.json`. The installer copies the source to `extensions/<id>/` and stores extension data in `extensions/data/<id>/` within the workspace. QQ Bot supports per-instance OneBot connections and AI settings, with optional instance queries through LauncherGo MCP.

LauncherGo deploys the required Server Bridge 3.0.0 server mod when it creates or starts an instance. Open **Server Bridge** in the instance configuration to check its connection, choose the information it shares, or reset its settings. The bridge supplies server TPS, player information, and events, and includes LithosProbe health monitoring and profiling. Network hooks can deliver supported bridge and extension events per instance over HTTP or SMTP.

## Data and Runtime

The default workspace is `%LOCALAPPDATA%\LauncherGo` and can be changed in Settings. `servers` stores server packages, `servers\installed` stores extracted server files, and `profiles\profiles.json` records profiles and their data directories. Instance logs are under each profile's `Logs` directory. Backups are stored in `Backups` or the configured compression directory.

Each server runs in the separate `LauncherGo.ServerHost` process. Servers can continue running after the desktop window closes, and LauncherGo reconnects when reopened. Scheduled tasks are managed by the desktop application. Enable **Minimize to tray on close** to keep them running after closing the window.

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
| `installer` / `.github/workflows` | Windows installer and release automation |

## Development

Development requires the .NET 10 SDK. Windows x64 is the current official packaging target. Run the following PowerShell commands from the repository root.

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
dotnet build .\LauncherGo.Services\EmbeddedMods\VsslAuthMod\VsslAuthMod.csproj -c Release
```

After editing an instance’s `ModConfig/serverauth.json` manually, run `/serverauth reload` in the server console to reload its authentication settings. [ServerAuth configuration guide](./docs/serverauth-oauth2.md)

### Publish the Windows x64 Small Package

Restore the Windows x64 dependencies from the repository root, then publish with the small-package profile. The output goes to `artifacts\publish\small-package`. The target machine needs the .NET 10 and ASP.NET Core 10 x64 runtimes.

```powershell
dotnet restore .\LauncherGo.slnx -r win-x64
$smallPackageProfile = "$PWD\LauncherGo.App\Properties\PublishProfiles\SmallPackage-win-x64.pubxml"
dotnet publish .\LauncherGo.App\LauncherGo.App.csproj -c Release --no-restore "-p:PublishProfileFullPath=$smallPackageProfile" -o .\artifacts\publish\small-package
```

## License and Notices

LauncherGo is licensed under the MIT License. See [LICENSE](./LICENSE) and [NOTICE](./NOTICE). The complete dependency inventory, license mapping, and release requirements are documented in [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md), with license texts in [THIRD-PARTY-LICENSES](./THIRD-PARTY-LICENSES).

Copyright `Copyright (c) 2026 HansJack`. The project is maintained by HansJack, a member of VSCN-Studio.
