# LauncherGo

<p align="center">
  <strong>简体中文</strong> |
  <a href="./README_en.md">English</a>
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
  <strong>Vintage Story 第二代服务器启动器</strong><br/>
  <span>由微尘工作室（Vintage Story CN Studio, VSCN）开发与维护</span>
</p>

## 项目定位

LauncherGo 是面向 Vintage Story 服务器的桌面启动器，提供实例管理、服务端配置、进程启停和日志查看。

本项目使用 MIT 许可证开源。你可以使用、复制、修改、分发、再授权或销售本项目，但必须在副本或实质性部分中保留版权声明和 MIT 许可证文本。项目不提供任何明示或默示担保；第三方组件仍适用其各自的许可证。

## 版本信息

| 项目 | 当前情况 |
| --- | --- |
| 软件版本 | 当前版本 `3.0.0`；Windows 打包和 Release 发布由 `.github/workflows/windows-packages.yml`、`.github/workflows/publish-release.yml` 的版本输入或 `v*` 标签覆盖 `Version` 与 `InformationalVersion` |
| 产品阶段 | 第二代开服器，持续开发中 |
| 目标框架 | `.NET net10.0` |
| 桌面 UI | `Avalonia 12.2.0` 与 `Semi.Avalonia 12.1.0.2` |
| 默认运行平台 | 当前发布工作流打包 `win-x64`，产出联网安装包和完整自包含便携包 |
| Vintage Story 服务端版本 | 由官方或第三方服务端索引下载，实例档案按选择的服务端版本运行 |

## 当前功能

| 模块 | 当前实现 |
| --- | --- |
| 实例 | 从已安装服务端版本创建实例，或导入现有服务端目录 |
| 服务端配置 | 编辑、导入和保存实例的 `serverconfig.json` |
| 进程控制 | 启动或停止选中的 Vintage Story 服务端 |
| 日志 | 实时查看服务端日志，或打开实例日志目录 |
| 启动器设置 | 调整 Semi.Avalonia 主题、工作区目录和关闭窗口行为 |
| 布局 | 可拖拽调整实例列表与工作区的宽度比例 |

## 开发团队

| 项目 | 内容 |
| --- | --- |
| 工作室名称 | 微尘工作室（Vintage Story CN Studio） |
| 简称 | VSCN |
| 主要方向 | Vintage Story 中文社区生态、服务器工具、模组工具、信息服务与社区基础设施 |

## 工作室开发项目

| 项目 | 说明 |
| --- | --- |
| LauncherGo | 第二代 Vintage Story 开服器 |

## 工作室维护内容

| 内容 | 说明 |
| --- | --- |
| 复古物语中文社区 | 面向中文玩家与服务器管理员的社区维护 |
| 复古物语中文模组网 | 中文模组发布、索引与相关内容维护 |
| 中文社区游戏服务器 | 社区服务器运行、维护与配套服务 |

## 项目结构

| 路径 | 说明 |
| --- | --- |
| `LauncherGo.App` | Avalonia 应用入口、宿主、主题与全局资源 |
| `LauncherGo.ServerHost` | 独立服务端进程宿主、可恢复控制通道与异常退出清理 |
| `LauncherGo.Ui` | 精简主窗口与界面逻辑 |
| `LauncherGo.Services` | 实例、服务端配置、进程和日志服务 |
| `LauncherGo.Abstractions` | 服务接口与跨层抽象 |
| `LauncherGo.Domains` | 领域模型、配置模型、枚举与数据结构 |
| `installer` | Inno Setup Windows 安装包脚本 |
| `.github/workflows` | Windows 打包与 Release 发布工作流 |

## 开源项目使用与第三方声明

LauncherGo 使用下列开源项目构建或发布。这里列出直接依赖和发布工具；完整的运行时与传递依赖审计、许可证映射和发布检查见 [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md)。第三方项目的版权、商标和许可证不因 LauncherGo 采用 MIT 许可证而改变。

| 项目 | 当前用途 | 当前引用版本 |
| --- | --- | --- |
| Avalonia | 跨平台桌面 UI 框架 | `12.2.0` |
| Avalonia.Desktop | 桌面应用运行支持 | `12.2.0` |
| Semi.Avalonia | Avalonia 界面主题 | `12.1.0.2` |
| AvaloniaUI.DiagnosticsSupport | Debug 环境诊断支持 | `2.2.1` |
| Microsoft.Extensions.Hosting | 应用宿主与依赖注入基础 | `10.0.1` |
| Microsoft.Extensions.DependencyInjection.Abstractions | 依赖注入抽象 | `10.0.1` |
| Microsoft.Extensions.Hosting.Abstractions | 宿主抽象 | `10.0.1` |
| Microsoft.Extensions.Logging.Abstractions | 日志抽象 | `10.0.1` |
| Microsoft.Data.Sqlite | QQ 机器人等本地数据存储 | `10.0.7` |
| Serilog | 软件日志记录 | `4.3.1` |
| Serilog.Enrichers.Thread | 日志线程信息扩展 | `4.0.0` |
| Serilog.Extensions.Logging | Microsoft Logging 与 Serilog 集成 | `10.0.0` |
| Serilog.Sinks.File | 文件日志输出 | `7.0.0` |
| protobuf-net | Vintage Story 与机器人相关数据处理 | `3.2.56` |
| System.Management | Windows 管理信息访问 | `10.0.8` |
| ZstdSharp.Port | Zstandard 压缩数据处理 | `0.8.6` |
| actions/checkout | GitHub Actions 拉取仓库 | `v4` |
| actions/setup-dotnet | GitHub Actions 配置 .NET SDK | `v4` |
| actions/upload-artifact | GitHub Actions 上传构建产物 | `v4` |
| softprops/action-gh-release | GitHub Release 创建与产物上传 | `v2` |
| Inno Setup | Windows 安装包生成 | `6.x` |

以上开源项目的版权与许可归各自项目所有，实际许可证以对应项目仓库和 NuGet 包声明为准。发布二进制或安装包时，应保留 `LICENSE`、`NOTICE`、`THIRD-PARTY-NOTICES.md` 和 [THIRD-PARTY-LICENSES](./THIRD-PARTY-LICENSES) 中适用的第三方许可证文本。

## 开发环境

| 项目 | 要求 |
| --- | --- |
| .NET SDK | `10.0.x` |
| 推荐系统 | Windows 10 或更高版本 |
| 运行系统 | Avalonia 支持跨平台运行，但当前发布工作流主要面向 Windows x64 |

## 本地运行

```powershell
dotnet restore .\LauncherGo.App\LauncherGo.App.csproj
dotnet run --project .\LauncherGo.App\LauncherGo.App.csproj
```

## 热重载开发

```powershell
dotnet watch run --project .\LauncherGo.App\LauncherGo.App.csproj
```

如果热重载时程序集被占用，需要先结束正在运行的 `LauncherGo.App` 进程，再重新执行命令。

## 构建

```powershell
dotnet build .\LauncherGo.App\LauncherGo.App.csproj -c Release
```

## 许可证

LauncherGo 使用 [MIT License](./LICENSE)。

版权所有 `Copyright (c) 2026 HansJack`。项目所有者仍为 HansJack，隶属于 VSCN-Studio 团队。

版权声明见 [NOTICE](./NOTICE)，第三方依赖与发布审计说明见
[THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md)。发布二进制或安装包时应一并携带这些文件。
完整的第三方许可证正文位于
[THIRD-PARTY-LICENSES](./THIRD-PARTY-LICENSES)。
