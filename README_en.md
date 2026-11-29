# LauncherGo

<p align="center">
  <a href="./README.md">简体中文</a> |
  <strong>English</strong>
</p>

<p align="center">
  <a href="https://github.com/vscn-studio/LauncherGo/releases"><img alt="GitHub Release" src="https://img.shields.io/github/v/release/vscn-studio/LauncherGo?include_prereleases&amp;sort=semver"></a>
  <a href="https://github.com/vscn-studio/LauncherGo/releases"><img alt="Total Downloads" src="https://img.shields.io/github/downloads/vscn-studio/LauncherGo/total?logo=github&amp;label=downloads"></a>
  <a href="https://github.com/vscn-studio/LauncherGo/stargazers"><img alt="GitHub Stars" src="https://img.shields.io/github/stars/vscn-studio/LauncherGo?logo=github&amp;style=flat"></a>
  <a href="https://github.com/vscn-studio/LauncherGo/actions/workflows/windows-packages.yml"><img alt="Windows Build" src="https://github.com/vscn-studio/LauncherGo/actions/workflows/windows-packages.yml/badge.svg?branch=2.0.0"></a>
  <a href="https://github.com/vscn-studio/LauncherGo/actions/workflows/windows-packages.yml"><img alt="Windows Build Count" src="https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fapi.github.com%2Frepos%2Fvscn-studio%2FLauncherGo%2Factions%2Fworkflows%2Fwindows-packages.yml%2Fruns%3Fper_page%3D1&amp;query=%24.total_count&amp;label=builds&amp;logo=githubactions"></a>
  <a href="./LICENSE"><img alt="License" src="https://img.shields.io/github/license/vscn-studio/LauncherGo"></a>
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&amp;logoColor=white">
  <img alt="Avalonia 12" src="https://img.shields.io/badge/Avalonia-12.2.0-8B44AC">
</p>

<p align="center">
  <strong>The second-generation Vintage Story server launcher</strong><br/>
  <span>Developed and maintained by Vintage Story CN Studio, also known as VSCN</span>
</p>

## Project Positioning

LauncherGo is a desktop launcher for Vintage Story servers. It provides instance management, server configuration, process control, and log viewing.

This project is open source under the MIT License. You may use, copy, modify, distribute, sublicense, or sell the project, provided that copies or substantial portions retain the copyright notice and MIT License text. The project is provided without warranty, and third-party components continue to be governed by their own licenses.

## Version Information

| Item | Current Status |
| --- | --- |
| Application version | Current version `3.0.0`; Windows packaging and Release publishing override `Version` and `InformationalVersion` through `.github/workflows/windows-packages.yml`, `.github/workflows/publish-release.yml`, or `v*` tags |
| Product stage | Second-generation server launcher, under active development |
| Target framework | `.NET net10.0` |
| Desktop UI | `Avalonia 12.2.0` and `Semi.Avalonia 12.1.0.2` |
| Default release platform | The current release workflows package `win-x64` as an online installer and fully self-contained portable package |
| Vintage Story server version | Server versions are downloaded from the official or configured third-party server catalog, and each profile runs the selected version |

## Current Features

| Area | Current Implementation |
| --- | --- |
| Instances | Create profiles from installed server versions or import existing server directories |
| Server configuration | Edit, import, and save an instance's `serverconfig.json` |
| Process control | Start and stop the selected Vintage Story server |
| Logs | View live server logs or open the instance log directory |
| Launcher settings | Change Semi.Avalonia theme, workspace directory, and close behavior |
| Layout | Drag the divider to adjust the instance list and workspace proportions |

## Development Team

| Item | Content |
| --- | --- |
| Studio name | 微尘工作室（Vintage Story CN Studio） |
| Short name | VSCN |
| Main direction | Vintage Story Chinese community ecosystem, server tools, mod tools, information services, and community infrastructure |

## Studio Projects

| Project | Description |
| --- | --- |
| LauncherGo | Second-generation Vintage Story server launcher |

## Studio Maintenance

| Area | Description |
| --- | --- |
| 复古物语中文社区 | Community maintenance for Chinese players and server administrators |
| 复古物语中文模组网 | Chinese mod publishing, indexing, and related content maintenance |
| 中文社区游戏服务器 | Community server operation, maintenance, and supporting services |

## Project Structure

| Path | Description |
| --- | --- |
| `LauncherGo.App` | Avalonia application entry point, host, theme, and global resources |
| `LauncherGo.ServerHost` | Independent server process host, recoverable control channel, and crash cleanup |
| `LauncherGo.Ui` | Simplified main window and interface logic |
| `LauncherGo.Services` | Instance, server configuration, process, and log services |
| `LauncherGo.Abstractions` | Service interfaces and cross-layer abstractions |
| `LauncherGo.Domains` | Domain models, configuration models, enums, and data structures |
| `installer` | Inno Setup script for Windows installer packages |
| `.github/workflows` | Windows packaging and Release publishing |

## Open Source Components and Third-Party Notices

LauncherGo uses the following open-source projects to build or publish the application. This list covers direct dependencies and release tooling; the complete runtime and transitive-dependency audit, license mapping, and release checks are in [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md). Third-party copyrights, trademarks, and licenses do not change because LauncherGo itself is MIT-licensed.

| Project | Usage | Referenced Version |
| --- | --- | --- |
| Avalonia | Cross-platform desktop UI framework | `12.2.0` |
| Avalonia.Desktop | Desktop application runtime support | `12.2.0` |
| Semi.Avalonia | Avalonia theme | `12.1.0.2` |
| AvaloniaUI.DiagnosticsSupport | Debug diagnostics support | `2.2.1` |
| Microsoft.Extensions.Hosting | Application hosting and dependency injection foundation | `10.0.1` |
| Microsoft.Extensions.DependencyInjection.Abstractions | Dependency injection abstractions | `10.0.1` |
| Microsoft.Extensions.Hosting.Abstractions | Hosting abstractions | `10.0.1` |
| Microsoft.Extensions.Logging.Abstractions | Logging abstractions | `10.0.1` |
| Microsoft.Data.Sqlite | Local data storage used by supporting services | `10.0.7` |
| Serilog | Application logging | `4.3.1` |
| Serilog.Enrichers.Thread | Thread information enrichment for logs | `4.0.0` |
| Serilog.Extensions.Logging | Microsoft Logging integration for Serilog | `10.0.0` |
| Serilog.Sinks.File | File log output | `7.0.0` |
| protobuf-net | Protobuf data handling used by supporting services | `3.2.56` |
| System.Management | Windows management information access | `10.0.8` |
| ZstdSharp.Port | Zstandard compressed data handling | `0.8.6` |
| actions/checkout | GitHub Actions repository checkout | `v4` |
| actions/setup-dotnet | GitHub Actions .NET SDK setup | `v4` |
| actions/upload-artifact | GitHub Actions artifact upload | `v4` |
| softprops/action-gh-release | GitHub Release creation and asset upload | `v2` |
| Inno Setup | Windows installer generation | `6.x` |

The copyrights and licenses of the projects above belong to their respective owners. The authoritative license text is the one declared by each upstream repository and NuGet package. Binary and installer releases must retain `LICENSE`, `NOTICE`, `THIRD-PARTY-NOTICES.md`, and applicable third-party license texts in [THIRD-PARTY-LICENSES](./THIRD-PARTY-LICENSES).

## Development Environment

| Item | Requirement |
| --- | --- |
| .NET SDK | `10.0.x` |
| Recommended system | Windows 10 or later |
| Runtime system | Avalonia supports cross-platform runtime, while the current release workflow mainly targets Windows x64 |

## Local Run

```powershell
dotnet restore .\LauncherGo.App\LauncherGo.App.csproj
dotnet run --project .\LauncherGo.App\LauncherGo.App.csproj
```

## Hot Reload Development

```powershell
dotnet watch run --project .\LauncherGo.App\LauncherGo.App.csproj
```

If hot reload fails because assemblies are locked, stop the running `LauncherGo.App` process and run the command again.

## Build

```powershell
dotnet build .\LauncherGo.App\LauncherGo.App.csproj -c Release
```

## License

LauncherGo is licensed under the [MIT License](./LICENSE).

Copyright `Copyright (c) 2026 HansJack`. The project owner remains HansJack, a member of the VSCN-Studio team.

See [NOTICE](./NOTICE) for the project copyright notice and
[THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md) for dependency notices and
release audit notes. Complete license texts are in
[THIRD-PARTY-LICENSES](./THIRD-PARTY-LICENSES). Binary and installer releases
should ship these files.
