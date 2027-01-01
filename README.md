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
  <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11.0-512BD4?logo=dotnet&amp;logoColor=white">
  <img alt="Avalonia 12" src="https://img.shields.io/badge/Avalonia-12.2.0-8B44AC">
</p>

<p align="center">
  <strong>Vintage Story 第三代服务器启动器</strong><br/>
  <span>由微尘工作室（Vintage Story CN Studio, VSCN）开发与维护</span>
</p>

## 简介

[项目主页与使用文档](https://vscn-studio.github.io/LauncherGo/) · [版本记录](https://vscn-studio.github.io/LauncherGo/releases/)

LauncherGo 3.0 系列面向 Vintage Story 服主，集中管理服务器版本、多个独立实例、存档、模组、日志和计划任务。官方发布包面向 Windows x64 和 Linux x64，同一版本的实例可以共用服务端程序和保持各自的数据目录。

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="./docs/images/instances-dark.png">
  <img src="./docs/images/instances-light.png" alt="LauncherGo 3.0.0 实例页，显示三个示例服务器、运行状态、端口和每行的操作按钮">
</picture>

实例名称左侧的圆点表示服务器状态。操作列的折线图按钮打开该实例的服务器报告。截图使用示例实例，可查看[日间](./docs/images/instances-light.png)或[夜间](./docs/images/instances-dark.png)界面。

## 下载与安装

[下载已发布版本](https://github.com/vscn-studio/LauncherGo/releases) · [3.0.4 更新说明](./docs/releases/v3.0.4.zh-CN.md) · [3.0.3 更新说明](./docs/releases/v3.0.3.zh-CN.md) · [3.0.2 更新说明](./docs/releases/v3.0.2.zh-CN.md)

- **联网安装版** `LauncherGo-Setup-<版本>-win-x64.exe` 会检查并按需安装 .NET 11 和 ASP.NET Core 11 运行时。
- **便携版** `LauncherGo-portable-<版本>-win-x64.zip` 完整解压后运行 `LauncherGo.App.exe`。启动器与 ServerHost 共用系统 x64 .NET 11 和 ASP.NET Core 11，缺少运行时时会弹出安装提示。

- **Linux x64 命令行版**提供独立的 Debian 包和便携包，可在 SSH 中管理实例、模组、日志和备份，使用 systemd 用户服务运行计划任务与扩展。[安装 CLI 和 systemd 服务](./docs/linux-cli.md)
- **Linux 桌面版**提供 `launchergo_<版本>_amd64.deb` 和 `LauncherGo-portable-<版本>-linux-x64.tar.gz`，可分别下载。两个包共用系统 x64 .NET 11 和 ASP.NET Core 11。在 Debian/Ubuntu 中运行 `sudo apt install ./launchergo_3.0.3_amd64.deb`，从应用菜单或终端运行 `launchergo`。便携版解压后运行目录内的 `./LauncherGo.App`。[Linux 安装、更新与打包](./docs/linux-packaging.md)
- **Linux 运行时**可通过 APT、Snap 或 paru 安装。Snap 用户执行 `sudo snap install aspnetcore-runtime-110` 后即可使用 `.deb` 或便携版。Arch Linux 用户执行 `paru -S aspnet-runtime-bin` 后使用便携版。[运行时与可选 SDK 安装步骤](./docs/linux-packaging.md#安装-net-11-运行时)

> [!WARNING]
> 从 2.x 升级前，请先停止服务并备份工作区、外部实例目录和启动器首选项。旧版小体积包用户请下载完整的 3.0.3 安装版或便携包。[2.x 升级与回退步骤](#upgrade-2x)

### 首次开服

首次打开启动器时，按引导选择语言、外观和工作区。可以使用默认目录，也可以打开已有工作区。以后可以在「设置 → 服务器实例」更改目录。「设置 → 通用 → 重置启动器设置」会恢复语言、外观、启动和集成等首选项，并在确认工作区后重新打开启动引导。服务器、存档、已安装扩展及其配置保留在原目录。

1. 在首次引导中下载当前平台的服务端或导入官方压缩包。也可以跳过这一步，稍后在「版本」页面操作。Windows 使用 `vs_server_win-x64_<版本>.zip`，Linux 使用 `vs_server_linux-x64_<版本>.tar.gz`。
2. 在「实例」页面创建实例，填写名称、选择服务端版本，并确认部署纯服务端模组 Server Bridge。玩家客户端无需安装它。
3. 打开实例配置设置服务器参数，之后从实例列表启动服务器。
4. 使用实例控制台查看输出并发送服务器命令。

导入已有服务器时，先准备匹配的服务端版本，再选择「导入服务端目录」并指向包含 `serverconfig.json` 的数据目录。启动前请核对实例显示的版本。

### Stratum 服务端

在「版本」顶部切换「原版」和「Stratum」。Stratum 表格列出当前平台的 GitHub 稳定版、预发行版和已安装构建，也支持导入本地 ZIP、发行目录或官方源码目录。下载进度可在操作按钮和通知面板查看。创建或导入实例时可选择服务端及构建；已有实例可在操作列的「实例设置」中改名，或停服后更改构建。切换服务端类型需要相同的基础游戏版本。「配置」用于编辑玩法、防护、性能、命令权限和角色，「Stratum 运行管理」提供实时指标、诊断、区块预生成和审计日志。[原版与 Stratum 的差异及操作说明](./docs/stratum.md)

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

### 存档编辑器

在实例的「存档」列表点击铅笔。编辑器可以浏览 SQLite 表和二进制记录、编辑玩家与世界、按坐标检查区块、渲染地图、比较两个世界并预览修复。需要写入时点击「创建编辑副本」，完成后用「另存为新存档」导出。备份与历史版本位于实例目录的 `Backups/SaveEditor/`。[操作说明、终端命令与兼容范围](docs/save-editor.md)

### 服务器报告

实例列表的「在线玩家」「平均TPS」和「内存」卡片显示最近两分钟的趋势。点击卡片右侧的小折线可放大查看。玩家与 TPS 面板还显示各实例的当前读数，平均 TPS 只计入返回有效读数的实例。内存按启动器和所有运行中实例的进程工作集求和。曲线下方列出各进程的 PID、内存占用和占比。实例读数缺失时，合计显示为「—」。趋势数据仅用于实时显示。

1. 在「实例配置 → 服务器桥接」检查连接并开启性能信息。启动实例后，点击实例操作列的「服务器报告」。
2. 选择「采集健康报告」查看 TPS、Tick 耗时、CPU、内存、GC、区块、实体和网络的变化。总览、Tick 健康状况、性能时间线和异常时刻可以配合定位卡顿发生的时间。
3. 要查哪个线程、函数或模组占用采样时间，设置 1–300 秒后点击「性能采样」，在「性能分析器」展开调用树，在「模组分析」查看采样归属和已加载模组。
4. 报告保存在实例的 `Logs/lithosprobe-*.json.gz`。服务器停机后仍可选择历史报告，或用「打开报告文件」查看其他机器导出的 JSON 或 GZip 文件。桥接集成了 imtsubaki（tsu）的 LithosProbe。[模组说明及署名](./LauncherGo.Services/EmbeddedMods/serverbridge/README.txt)

### 扩展库

在「扩展 → 扩展库 → 可安装」选择在线目录中的扩展，也可从 Git 或含 `manifest.json` 的本地目录导入。在线目录和 Git 安装需要 Git，编译源码扩展还需要 .NET 11 SDK。安装后到「已安装」启用，扩展页面随即出现在二级侧栏。支持停用、重启、卸载和查看日志。

| 官方扩展 | 用途 |
| --- | --- |
| ServerAuth | 管理实例认证模组、玩家认证、Discourse 和 OAuth2/OIDC。 |
| QQ Bot | 按实例配置 OneBot 连接、群组和 AI。支持群聊问答、ModDB 语义搜索和定时推送、入站 Webhook 通知。管理员可通过 `/ai` 调用 MCP 查询日志、管理实例和存档、对比模组版本。可用工具取决于管理员权限和群绑定。 |
| Server Map | 部署地图模组，管理每个实例的网页地图、渲染进度和缓存。 |
| TCP Gateway | 管理多后端路由、健康检查、玩家转移和维护疏散。 |
| MVL Modpack | 按实例设置发布开关和端口，生成 MVL 可导入的 `modpack.json` 链接。 |

扩展运行在启动器进程内，请选择可信来源。网络钩子会根据实例启用的桥接事件及扩展功能提供可订阅的事件，通过 HTTP 或 SMTP 投递。[扩展开发指南](./docs/extensions.md) · [官方扩展源码](./plugins)

## 数据与运行方式

Windows 默认工作区为 `%LOCALAPPDATA%\LauncherGo`，Linux 默认为 `~/.local/share/LauncherGo`（遵循 `XDG_DATA_HOME`），可在设置中更改。`servers` 存放服务端包，`servers\installed` 存放解压后的服务端，`profiles\profiles.json` 记录实例和数据目录。实例日志位于各自的 `Logs` 目录，备份位于 `Backups` 或所选压缩目录。

在「实例配置 → 安全与维护 → 日志存档保留天数」设置每个实例的保留期限。默认值 `0` 表示永久保留，请留意磁盘空间。填写正整数后，启动器在开服前和运行期间每小时检查 `Logs/Archive`，按每次归档中最后写入的日志计算保留天数，整组到期后清理。在日志浏览器中点击「加载更早日志」可逐次查看历史归档。

服务器由独立的 `LauncherGo.ServerHost` 进程托管。关闭桌面窗口后服务器仍可运行，重新打开启动器后会恢复连接。计划任务由桌面程序调度，需要持续运行时可启用关闭窗口后最小化到托盘。

在实例的 **配置计划任务 → 定时开关服** 中，开启 **无人在线自动关服** 并设置连续无人时长（默认 30 分钟）。此功能可单独启用。服务器就绪且无人在线时开始计时，玩家上线会重置计时。调度器每分钟检查一次，到时按配置备份、导出日志并再次确认无人在线。若同时启用了按时段开关服，提前关服后会等到下一个开服时段再自动启动，期间仍可手动开服。

通过启动器内的更新或「重启启动器」替换桌面进程时，正在运行的 FRP 隧道、EasyTier 房间、服务器地图和 TCP 网关继续运行。桌面重新打开后会接管这些服务，并重新连接之前开启的 MCP 和 QQ 机器人（扩展 3.0.2 起）。桌面重启期间，QQ 指令和 MCP 请求会短暂中断。第一次从缺少交接功能的旧版升级时，服务仍按旧版的退出设置处理。

游戏子进程按服务端自己的 `runtimeconfig.json` 选择已安装的 x64 .NET，包括配置声明的补丁和跨版本策略。例如 Vintage Story 1.22.7 默认需要 .NET 10。缺少配置文件时，启动器会弹窗选择本次使用的运行时，后台崩溃重启沿用该选择。安装的扩展位于工作区的 `extensions/<id>/`，各自的设置位于 `extensions/data/<id>/`，卸载扩展会保留这些设置。[Windows 发布与运行时](./docs/windows-packaging.md)

<a id="upgrade-2x"></a>

## 从 2.x 升级或回退

1. **在 2.x 中停服并备份。** 记下工作区、每个实例的版本及数据目录，暂时关闭服务器、机器人和网络服务的自启动。正常停服并等待存档写完，停止地图、网关等后台进程，再退出托盘中的启动器。备份整个工作区、位于工作区以外的实例和自定义数据库，以及 `%LOCALAPPDATA%\LauncherGo\launcher-preferences.json`。其中可能有令牌和凭据，请私下保存。
2. **安装 3.0.3。** 便携包解压到新的程序目录。首次打开后在设置中核对原工作区，在实例列表中核对版本、数据目录、存档和端口。使用同一数据目录时只运行一个版本的启动器。
3. **核对迁移结果。** 启动器识别旧首选项时，先在原文件旁保留 `launcher-preferences.json.v2.bak`。实例 ID、默认实例及通用设置继续使用。旧机器人和网关设置分别写入工作区的 `extensions/data/qqbot/settings.json`、`extensions/data/gateway/settings.json`，保留已有扩展配置。QQ 账号绑定继续使用原数据库。FRP 首次打开时导入旧启动配置。需要地图、认证、QQ 或网关的实例请在扩展库安装并启用对应扩展。旧开放 API 的监听端口和自启动选项需按当前用途重新配置。
4. **先试运行一个实例。** 桥接检查会识别旧 Command Bridge 和 Server Bridge，列出需要安装、修复或启用的实例。旧模组副本归档到该实例的 `Backups/serverbridge/`。在控制台确认世界加载完成，采集一份健康报告，再检查玩家、模组、地图或机器人，最后恢复自启动和计划任务。使用旧 Harmony 等原生补丁的第三方模组需要与 .NET 11 兼容，可先在存档副本上验证。
5. **需要回退时**，先在 3.x 正常停服并退出全部相关进程，保留需要留档的新数据，再从升级前同一份备份还原工作区、外部实例及启动器首选项，使用原来的 2.x 程序和服务端版本启动。单独还原首选项备份无法还原存档、数据库和模组。

[3.0.0 更新说明](./docs/releases/v3.0.0.zh-CN.md) · [完整更新日志](./CHANGELOG.md)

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
| `docs` | GitHub Pages 网站与 Markdown 文档，VitePress 配置位于 `docs/.vitepress/` |
| `installer` / `packaging` / `scripts` / `.github/workflows` | Windows 与 Linux 打包和自动化发布 |

## 开发

文档网站使用 Node.js 24。在仓库根目录执行 `npm ci --prefix docs` 安装依赖，再执行 `npm --prefix docs run dev` 本地预览。执行 `npm --prefix docs run build` 生成静态网站到 `docs/.vitepress/dist/`。推送到 `3.0.0` 分支的文档变更会由 GitHub Actions 部署到 Pages。

开发需要 .NET 11 SDK。官方打包目标为 Windows x64 和 Linux x64。以下 PowerShell 命令均从仓库根目录执行。

### 本地运行

```powershell
dotnet restore .\LauncherGo.App\LauncherGo.App.csproj
dotnet run --project .\LauncherGo.App\LauncherGo.App.csproj
```

### 热重载开发

保存受支持的 C# 修改后，`dotnet watch` 会将变更应用到运行中的桌面程序。按 `Ctrl+C` 结束会话。

```powershell
dotnet watch run --project .\LauncherGo.App\LauncherGo.App.csproj
```

如果提示程序集被占用，请退出正在运行的 `LauncherGo.App` 开发实例，再重新执行命令。

### 构建与测试

只构建桌面应用及其依赖时，执行以下命令。

```powershell
dotnet build .\LauncherGo.App\LauncherGo.App.csproj -c Release
```

构建完整解决方案并使用本次构建的产物运行测试。

```powershell
dotnet restore .\LauncherGo.slnx
dotnet build .\LauncherGo.slnx -c Release
dotnet test .\LauncherGo.Tests\LauncherGo.Tests.csproj -c Release --no-build
```

也可以单独运行 `dotnet test .\LauncherGo.slnx -c Release`，由测试命令自动构建。

### 构建 ServerAuth 模组

将示例路径换成 Vintage Story 安装目录。项目会读取根目录中的 `VintagestoryAPI.dll`、`VintagestoryLib.dll`，以及 `Lib\protobuf-net.dll` 和 `Mods\VSSurvivalMod.dll`。

```powershell
$env:VINTAGE_STORY = 'C:\Games\VintageStory'
dotnet build .\LauncherGo.Services\EmbeddedMods\LauncherGoAuthMod\LauncherGoAuthMod.csproj -c Release
```

手动修改实例的 `ModConfig/serverauth.json` 后，可在服务器控制台执行 `/serverauth reload` 重载认证配置。[ServerAuth 配置说明](./docs/serverauth-oauth2.md)

同一 `VINTAGE_STORY` 目录也可用于编译 Server Bridge。游戏模组按游戏 API 的目标框架编译，在服务端选用的运行时中加载。调试模组时，将编译产物替换到 `LauncherGo.Services/EmbeddedMods/serverbridge/`，重新构建启动器后用测试实例验证部署。

```powershell
dotnet build .\LauncherGo.Services\EmbeddedMods\LauncherGoServerBridgeMod\LauncherGoServerBridgeMod.csproj -c Release
```

### 单独打包游戏模组

在仓库根目录用 PowerShell 7 运行 `./scripts/package-mods.ps1`，可在 `artifacts/release-mods/` 生成 ServerAuth、Server Bridge、Gateway Redirect 和 Server Map 的独立 ZIP。**Publish Release** 工作流会将这四个文件作为附件上传到 [GitHub Releases](https://github.com/vscn-studio/LauncherGo/releases)。

### 发布 Linux x64 安装包和便携包

在 x86_64 Linux 上安装 .NET 11 SDK、Bash、GNU tar 和 `dpkg-deb`，从仓库根目录运行。生成的两个包位于 `artifacts/linux/`。

```bash
bash scripts/package-linux.sh
```

### 发布 Windows x64 安装包和便携包

安装 PowerShell 7、.NET 11 SDK 和 Inno Setup 6 后，从仓库根目录运行。安装包和便携 ZIP 分别输出到 `artifacts/installer/` 和 `artifacts/portable/`。[Windows 打包](docs/windows-packaging.md)

```powershell
./scripts/package-windows.ps1 -Version 3.0.4
```

## 许可证与声明

LauncherGo 和官方扩展的原创代码采用 MIT 许可证。每个扩展根目录都有自己的 `LICENSE`。Debian 安装版可在 `/usr/share/doc/launchergo/copyright` 查阅版权、许可及源码来源。[项目许可证](./LICENSE) · [版权声明](./NOTICE) · [组件清单与源码](./THIRD-PARTY-NOTICES.md) · [第三方许可全文](./THIRD-PARTY-LICENSES)

版权所有 `Copyright (c) 2026 HansJack`。项目由 HansJack 维护，隶属于 VSCN-Studio。
