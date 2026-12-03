# LauncherGo

<p align="center">
  <strong>简体中文</strong> |
  <a href="./README_en.md">English</a>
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
  <strong>Vintage Story 第三代服务器启动器</strong><br/>
  <span>由微尘工作室（Vintage Story CN Studio, VSCN）开发与维护</span>
</p>

## 简介

LauncherGo 3.0.0 面向 Vintage Story 服主，集中管理服务器版本、多个独立实例、存档、模组、日志和计划任务。官方发布包面向 Windows x64，同一版本的实例可以共用服务端程序和保持各自的数据目录。

## 下载与安装

[下载已发布版本](https://github.com/vscn-studio/LauncherGo/releases) · [3.0.0 版本说明](./docs/releases/v3.0.0.zh-CN.md)

- **联网安装版** `LauncherGo-Setup-<版本>-win-x64.exe` 会检查并按需安装 .NET 10 和 ASP.NET Core 10 运行时。
- **便携版** `LauncherGo-portable-<版本>-win-x64.zip` 自带运行时，解压后运行 `LauncherGo.App.exe`。

首次开服的步骤如下：

1. 在「版本」页面下载 Windows x64 服务端，或导入 `vs_server_win-x64_<版本>.zip`。
2. 在「实例」页面创建实例，填写名称并选择服务端版本。
3. 打开实例配置设置服务器参数，之后从实例列表启动服务器。
4. 使用实例控制台查看输出并发送服务器命令。

导入已有服务器时，先准备匹配的服务端版本，再选择「导入服务端目录」并指向包含 `serverconfig.json` 的数据目录。启动前请核对实例显示的版本。

## 功能

| 页面 | 功能 |
| --- | --- |
| 版本与实例 | 搜索、下载或导入服务端版本；创建、导入、排序和启停多个实例。 |
| 控制台与配置 | 查看实时输出、发送命令、配置快捷命令和日志过滤；按分类编辑服务器、网络及世界设置。 |
| 存档与模组 | 管理存档、备份和压缩；安装模组、处理依赖问题、编辑模组配置和检查更新。 |
| 日志与计划任务 | 跨实例搜索日志；定时启停、备份、广播、执行命令和导出日志，并查看执行记录。 |
| 玩家 | 跨实例查看玩家记录和相关日志；按 UID 管理访问状态，并在实例停止后清理玩家数据。 |
| 网络服务与集成 | 管理 FRP、EasyTier、MCP 服务及 Webhook/SMTP 通知。 |
| 扩展 | 从 Git 仓库或本地目录安装扩展，启用、停用、重启或卸载，并查看扩展日志和自定义页面。 |
| 设置 | 管理工作区、下载、语言、主题、启动行为和更新；查看故障排查信息。 |

扩展 SDK、清单格式、生命周期、宿主 API 和页面规范见[扩展开发指南](./docs/extensions.md)。扩展在启动器进程内运行，请仅启用可信来源的扩展。

`plugins/` 提供认证、ServerBridge、OneBot、含瓦片、POI 和 3D 视图的服务器地图，以及支持跨服转移的 TCP 网关五个参考扩展。在“扩展 → 扩展库 → 可安装”从在线列表安装，在“已安装”标签中管理。也可以从 Git 或含 `manifest.json` 的本地目录导入。每个项目的入口、页面和服务位于各自的 `src/`。安装器会复制源码到当前工作目录的 `extensions/<id>/`，扩展数据保存在 `extensions/data/<id>/`。认证、桥接和地图模组的配置随游戏实例保存。卸载后重新导入即可更新扩展。

## 数据与运行方式

默认工作区位于 `%LOCALAPPDATA%\LauncherGo`，可在设置中更改。`servers` 存放服务端包，`servers\installed` 存放解压后的服务端，`profiles\profiles.json` 记录实例和数据目录。实例日志位于各自的 `Logs` 目录，备份位于 `Backups` 或所选压缩目录。

服务器由独立的 `LauncherGo.ServerHost` 进程托管。关闭桌面窗口后服务器仍可运行，重新打开启动器后会恢复连接。计划任务由桌面程序调度，需要持续运行时可启用关闭窗口后最小化到托盘。

## 项目结构

| 项目 | 内容 |
| --- | --- |
| `LauncherGo.App` | 应用入口、依赖注入、托盘及全局资源 |
| `LauncherGo.ServerHost` | 后台服务器进程及命名管道控制通道 |
| `LauncherGo.Ui` | 主窗口、管理页面和日志浏览器 |
| `LauncherGo.Services` | 服务器、网络、扩展及其他业务服务 |
| `LauncherGo.PluginSdk` | 扩展清单、生命周期和宿主 API |
| `LauncherGo.Abstractions` / `LauncherGo.Domains` | 服务接口、领域模型和数据结构 |
| `LauncherGo.Tests` | 自动化测试 |
| `installer` / `.github/workflows` | Windows 安装包和自动化发布 |

## 开发

开发需要 .NET 10 SDK。Windows x64 是当前官方打包目标。

```powershell
dotnet restore .\LauncherGo.App\LauncherGo.App.csproj
dotnet run --project .\LauncherGo.App\LauncherGo.App.csproj
dotnet watch run --project .\LauncherGo.App\LauncherGo.App.csproj
dotnet build .\LauncherGo.slnx -c Release
dotnet test .\LauncherGo.slnx -c Release
```

热重载遇到程序集占用时，先结束正在运行的 `LauncherGo.App` 进程，再重新执行命令。

## 许可证与声明

LauncherGo 使用 MIT 许可证，详见 [LICENSE](./LICENSE) 和 [NOTICE](./NOTICE)。完整依赖清单、许可证映射及发布要求见 [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md)，第三方许可证正文位于 [THIRD-PARTY-LICENSES](./THIRD-PARTY-LICENSES)。

版权所有 `Copyright (c) 2026 HansJack`。项目由 HansJack 维护，隶属于 VSCN-Studio。
