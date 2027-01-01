# LauncherGo 扩展开发

**简体中文** · [English](./extensions.en-US.md)

LauncherGo 扩展使用 .NET 11 和随启动器分发的 `LauncherGo.PluginSdk`。每个扩展在仓库根目录提供一个 `manifest.json`，可注册页面、运行后台服务，并在当前工作目录保存自己的数据。

## 项目结构

仓库中的参考扩展采用相同的目录约定。简单扩展只需保留用到的目录。扩展入口由启动器加载，游戏模组由 Vintage Story 加载。需要两端配合时，可参考 Server Map 随扩展分发服务端模组的做法。

```text
MyExtension/
  manifest.json
  README.md
  .gitignore
  assets/icon.png               # 可选的扩展库图标
  src/
    MyExtension.csproj
    ServerToolsExtension.cs     # 生命周期、页面注册
    Views/                      # 页面、设置抽屉
    Services/                   # 后台任务和协议实现
    Configuration/              # 持久化设置的模型
    Resources/                  # 网页等内嵌资源
```

以下清单指定入口类型和源码项目，安装器根据它编译扩展。

```json
{
  "apiVersion": 1,
  "id": "example.server-tools",
  "name": "Server Tools",
  "version": "1.0.0",
  "description": "Server administration tools",
  "author": "Example",
  "icon": "assets/icon.png",
  "entryAssembly": "MyExtension.dll",
  "entryType": "MyExtension.ServerToolsExtension",
  "projectFile": "src/MyExtension.csproj"
}
```

- `apiVersion` 是宿主识别的清单协议，3.0.0 使用整数 `1`。`version` 是扩展自身的版本。`LauncherGo.PluginSdk` 的 NuGet 包版本为 `3.0.0`。
- `id` 长 2–64 个字符，首字符为小写字母或数字，后续可用小写字母、数字、点和连字符，末尾不可为点。`data`、`packages` 是工作区目录，`serverbridge` 已由内置桥接使用。发布后保持 ID 稳定，升级时才能找到同一份用户数据。
- `projectFile` 是相对清单的源码项目路径。`entryAssembly` 是相对于发布输出目录的程序集路径。预编译包省略 `projectFile`，此时 `entryAssembly` 相对清单。入口类实现 `ILauncherGoExtension`，提供公开的无参构造函数。省略 `entryType` 时，入口程序集内应只有一个非抽象实现。

`icon` 可填相对于清单的图片路径（例如 `assets/icon.png`），也可填 HTTPS 图片地址。将本地图片随扩展一同提交。扩展库和安装管理表使用同一个图标，省略或加载失败时显示 LauncherGo 图标。页面侧栏仍使用 `GetPages()` 中的 Lucide 图标名称。

宿主兼容旧名称 `launchergo-extension.json`。同一目录同时存在两种清单时优先使用 `manifest.json`。从本地安装时选择包含清单的单个扩展目录，从 Git 安装时将清单放在对应仓库的根目录。

在 `src/MyExtension.csproj` 中引用 SDK。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="LauncherGo.PluginSdk" Version="3.0.0" />
  </ItemGroup>
</Project>
```

## 构建和安装

Git 安装使用 `git`，编译源码需要支持 .NET 11 的 SDK。LauncherGo 安装目录下的 `extensions/packages` 包含 SDK 及其宿主依赖。本仓库的参考扩展通过 `plugins/Directory.Build.targets` 引用工作树中的 SDK，可以直接运行以下命令。

```powershell
dotnet build LauncherGo.slnx -c Release
dotnet test LauncherGo.Tests/LauncherGo.Tests.csproj -c Release --no-build
```

单独开发或发布扩展时，在扩展根目录创建以下 `NuGet.Config`，把本地包源改为启动器安装目录下的实际路径，再执行 `dotnet build src/MyExtension.csproj -c Release`。启动器的文件夹和 Git 安装流程会自动配置包源。

```xml
<configuration>
  <packageSources>
    <clear />
    <add key="LauncherGo" value="C:\Tools\LauncherGo\extensions\packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

在“扩展 → 扩展库 → 可安装”选择扩展并点击安装，或从标题栏导入本地目录、Git 仓库。在同一页的“已安装”标签中启用、重启或卸载。安装器复制所选扩展，在副本中发布到 `.launchergo-publish/`，验证后放入当前工作目录的 `extensions/<id>/`。标题旁的文件夹按钮可打开安装目录。修改开发源码后，卸载并重新导入即可测试新版。重启会重新加载已安装的副本。卸载保留 `extensions/data/<id>/` 中的配置。首次迁移旧版全局安装时，启用状态和扩展数据也会复制到当前工作目录。

扩展库从 GitHub 的 `3.0.0` 分支获取列表，再读取每个扩展目录的 `manifest.json`。维护列表时向 `extensions` 数组添加 `id` 和 `directory`，目录使用正斜杠，仓库根目录用空字符串。条目默认使用列表顶部的 `repository` 和 `branch`，也可以单独指定 HTTPS GitHub 仓库和分支。名称、版本、作者、描述和图标仅在扩展清单内填写。[列表文件](../plugins/catalog.json)

### 分发预编译扩展

在开发机上准备上述清单、项目和 NuGet 包源。从示例扩展根目录运行以下 PowerShell 命令。输出放在扩展源码的同级目录，用户解压后可直接导入，无需在目标机器安装 SDK。若扩展另有独立工作进程，还需为它提供运行时或声明其依赖。

```powershell
$packageDir = Join-Path (Split-Path -Parent $PWD.Path) 'ServerTools-package'
dotnet publish ./src/MyExtension.csproj -c Release -o $packageDir
if ($LASTEXITCODE -ne 0) { throw 'Extension publish failed' }
$manifest = Get-Content ./manifest.json -Raw | ConvertFrom-Json
$manifest.PSObject.Properties.Remove('projectFile')
$manifest | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $packageDir 'manifest.json') -Encoding utf8
if (Test-Path ./assets) { Copy-Item ./assets -Destination $packageDir -Recurse -Force }
```

保留完整发布输出，包括依赖、原生库和内容文件。对示例来说，导入目录的第一层应同时含有 `manifest.json` 与 `MyExtension.dll`。可在「已安装」启用后打开一次页面，重启扩展，再卸载并重新导入，验证配置能恢复。

## 生命周期和页面

```csharp
using Avalonia.Controls;
using LauncherGo.PluginSdk;

namespace MyExtension;

public sealed class ServerToolsExtension : ILauncherGoExtension
{
    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("overview", "Server Tools", "Server") { ChineseTitle = "服务器工具" }];

    public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken cancellationToken)
    {
        api.Log("Server Tools started.");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Control CreatePage(string pageId, ILauncherGoExtensionApi api, ILauncherGoExtensionUi ui)
    {
        var page = new StackPanel { Spacing = 8 };
        foreach (var instance in api.Instances.GetProfiles())
        {
            var status = api.Servers.GetCurrentStatus(instance.Id);
            var label = status.IsRunning ? ExtensionLayout.L("运行中", "Running") : ExtensionLayout.L("已停止", "Stopped");
            page.Children.Add(new TextBlock
            {
                Text = $"{instance.Name} · {label}",
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
        }
        return ExtensionLayout.Page(page);
    }
}
```

`StartAsync` 在扩展启用或启动器恢复已启用扩展时调用，随后宿主读取 `GetPages()`。每页的 ID 在扩展内唯一，打开页面时宿主将该 ID 传给 `CreatePage`。停用、重启、切换工作区或退出时调用 `StopAsync`。启动中途失败也可能进入停止流程，释放资源时应允许它们只完成了部分初始化。

宿主根据 `GetPages()` 显示侧栏入口和页面标题。页面只注册一次标题操作，例如 `ui.AddPageAction("RefreshCw", "刷新", RefreshAsync)`，返回的按钮支持绑定启用状态。图标名称使用 Lucide 名称。

- 用 `ExtensionLayout.IconTabs(("实例", "Server", instances), ("日志", "ScrollText", logs))` 创建带 Lucide 图标的圆角标签。窄窗口仅展开当前标签的名称。纯文本标签可继续使用 `ExtensionLayout.Tabs`，在列表标签里使用 `Page` 提供纵向滚动。`ui.Table` 接受列名和宽度、每行的值或控件、填满剩余宽度的列下标和空列表文案。用 `ui.IconButton` 提供行操作，低频操作可以放在 `ui.MenuButton` 菜单里。
- 多字段表单使用 `ui.OpenForm(title, form, submit)`。宿主固定底部取消和保存按钮，保存异常显示在表单中。表单可组合 `Fields`、`Choice`、`Integer`、`PathField` 和 `EditableRows`。只读详情使用 `ui.OpenDrawer(title, content)`。
- 用 `await ui.ConfirmAsync(title, message, accept, destructive: true)` 确认删除或重置。定时更新用 `RefreshWhileVisible`，事件订阅在页面移除或扩展停止时释放。
- 将 `ui.LogView()` 直接作为日志标签内容，即可使用计划任务同款日志视图。该视图按扩展 ID 显示 `api.Log` 写入的记录。

使用 JSON 设置的扩展可以通过 `new ExtensionSettingsFile<MySettings>(api.DataDirectory, () => new MySettings())` 读写 `settings.json`。`LoadAsync()` 在文件缺失或 JSON 格式无效时返回默认配置，`SaveAsync(settings)` 在写入完成后替换原文件。

## 宿主 API

`ILauncherGoExtensionApi` 提供稳定的常用服务属性，也提供 `GetService<T>()` 访问启动器已注册的其他服务。

- 实例和服务器由 `Instances`、`Configurations`、`Servers` 提供，支持读取实例、获取玩家和状态、启停服务器及发送命令。
- `GetProfileDataDirectory(profile)` 返回实例实际使用的数据目录。`GetBridgeEvents(profileId)` 可读取桥接事件历史，`CanRelayText(sender, text)` 使用启动器的聊天隐私过滤规则。
- 认证由 `Authentication` 提供，可读取和更新 ServerAuth 设置、管理玩家密码及模组状态。
- 服务器桥接由 `ServerBridge` 提供，支持查询、命令和事件订阅。扩展可订阅玩家和聊天事件，并将事件转发到自己的服务。
- 扩展可通过 `Webhooks.RegisterEvent` 提供事件 ID、中英文名称和按实例判断可用性的回调。用 `Webhooks.PublishEvent` 发布指定实例的事件，并在 `StopAsync` 释放注册。
- `Mcp.QueryInstanceToolAsync` 通过已启动的本机 MCP 服务读取指定实例的运行状态或模组清单。
- 网络服务由 `Frp`、`EasyTier` 提供。
- 自动化、模组、存档、更新、服务端包和本地传输由 `Automation`、`AutomationSettings`、`Mods`、`Saves`、`ModUpdates`、`ServerPackages`、`ServerTransport` 提供。
- `Log` 写入扩展日志页面。日志项包含时间、级别、扩展 ID 和消息。
- 独立工作进程可复用 `LauncherGo.PluginSdk.Hosting.BackgroundHostFiles` 的文件锁、心跳和进程身份检查。部署内置模组时，`EmbeddedModIdentity` 可校验元数据、生成安装目录名和检查名称冲突。
- 自定义 HTTP 网关可在扩展生命周期内启动 ASP.NET Core 服务。项目需要添加 `Microsoft.AspNetCore.App` framework reference，并在 `StopAsync` 中停止服务。
- 地图和管理界面通过 `GetPages` 与 `CreatePage` 实现。页面可组合 Avalonia 控件并调用实例、玩家和桥接 API。

`plugins/` 下的参考扩展目录 `lanchergo-qqbot`、`lanchergo-serverauth`、`lanchergo-gataway`、`lanchergo-servermap` 和 `lanchergo-mvlmodpack` 提供 QQ Bot、ServerAuth、TCP Gateway、Server Map 和 MVL Modpack。复杂设置使用右侧抽屉。清单中的扩展信息使用英文，界面可通过 `LauncherGoExtensionPage.ChineseTitle` 和 `ExtensionLayout.L` 提供中英文文本。Server Bridge 随启动器部署到每个实例，扩展可继续通过宿主桥接 API 获取数据。

接口的参数、返回值和取消令牌以 3.0.0 源码为准。需要读性能报告时，使用 `api.GetService<IServerReportService>()` 获取服务，`ListReports(profile)` 列出实例本地报告，`ReadAsync(path, token)` 读取 JSON/GZip，`CaptureAsync(profile, profilerSeconds, token)` 请求在线采集。省略采样秒数会生成健康报告。[SDK 入口](../LauncherGo.PluginSdk/ExtensionContracts.cs) · [宿主服务契约](../LauncherGo.Abstractions/Services) · [报告服务](../LauncherGo.Abstractions/Services/IServerReportService.cs)

### 注册实例事件

下面的成员可放进前面的 `ServerToolsExtension`，替换示例的 `StartAsync` 和 `StopAsync`。服务完成检查后调用 `PublishCheck`，传入真正完成检查的实例 ID。配置网络钩子时，宿主会用注册的回调判断每个实例是否支持这个事件。

```csharp
private IDisposable? _checkEvent;

public Task StartAsync(ILauncherGoExtensionApi api, CancellationToken token)
{
    _checkEvent = api.Webhooks.RegisterEvent(
        new("example.server-tools.checked", "Instance checked", "实例检查完成"),
        (profile, ct) => api.ServerBridge.GetServerBridgeModEnabledAsync(profile, ct));
    return Task.CompletedTask;
}

private static void PublishCheck(ILauncherGoExtensionApi api, string instanceId, string result) =>
    api.Webhooks.PublishEvent("example.server-tools.checked", instanceId, message: result);

public Task StopAsync(CancellationToken token)
{
    _checkEvent?.Dispose();
    _checkEvent = null;
    return Task.CompletedTask;
}
```

为自定义事件加上扩展 ID 前缀，名称提供英文和中文。由游戏桥接自身产生的事件可以设置 `FromServerBridge = true`，宿主还会检查实例的桥接事件开关。不要重复发布同一个桥接事件。[网络钩子接口](../LauncherGo.Abstractions/Services/IInstanceHookService.cs) · [ServerAuth 注册示例](../plugins/lanchergo-serverauth/src/ServerAuthExtension.cs)

### 桥接订阅和 MCP

- 使用 `api.ServerBridge.SubscribeAsync(profile, options, handler, token)` 获取一个 `ServerBridgeSubscription`。为聊天转发设置 `Events = ["chat"]` 和 `StartFromLatest = true`，避免进群时重播历史记录。先调用 `api.CanRelayText(sender, text)` 再转发聊天。为每个实例保存独立的订阅，在停用或切换实例时 `await subscription.DisposeAsync()`。[桥接订阅契约](../LauncherGo.Domains/Models/ServerBridgeModels.cs)
- `await api.Mcp.QueryInstanceToolAsync("instance_status", profile.Id, token)` 读取该实例的状态；另一个可用工具名为 `list_mods`。MCP 未启动、名称不受支持或工具返回错误时可能得到 `null`。连接错误和取消也可能抛出异常，UI 应能显示未连接状态。宿主管理本机连接和访问令牌。[MCP 接口](../LauncherGo.Abstractions/Services/IMcpService.cs)
- 后台回调更新 Avalonia 控件时切换到 UI 线程。页面卸载时释放页面的计时器和事件处理器。扩展停止时取消并等待自己的任务，释放网络监听、数据库、宿主事件订阅和进程句柄。扩展与启动器共享进程和账户权限，应只安装可信代码。

### 安装与排查

| 现象 | 检查方法 |
| --- | --- |
| 提示缺少清单或出现错误的扩展 | 选择单个扩展的根目录。多扩展 Git 仓库可通过目录条目安装指定子目录，本地导入时直接选择该子目录。 |
| 找不到 `LauncherGo.PluginSdk` 或无法构建 `net11.0` | 执行 `dotnet --list-sdks`，确认有 11.x SDK。检查启动器程序目录的 `extensions/packages` 中是否有 3.0.0 的 SDK、Abstractions 和 Domains 三个包。 |
| 安装后没有页面 | 在「已安装」启用，查看「扩展 → 日志」。核对入口 DLL、完整类型名、公开无参构造函数及页面 ID。源码仓库修改后需重新导入。 |
| 重启或卸载时文件被占用 | 到扩展日志中查看停用错误，确认工作进程、文件流及监听器已在停止流程中释放。持久数据放在 `api.DataDirectory`。 |

[ServerAuth](../plugins/lanchergo-serverauth) · [QQ Bot](../plugins/lanchergo-qqbot) · [Server Map](../plugins/lanchergo-servermap) · [TCP Gateway](../plugins/lanchergo-gataway) · [MVL Modpack](../plugins/lanchergo-mvlmodpack)
