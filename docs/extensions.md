# LauncherGo 扩展开发

LauncherGo 扩展使用 .NET 10 和随启动器分发的 `LauncherGo.PluginSdk`。每个扩展在仓库根目录提供一个 `manifest.json`，可注册页面、运行后台服务，并在当前工作目录保存自己的数据。

## 项目结构

五个参考扩展采用相同的目录约定。简单扩展只需保留用到的目录。

```text
MyExtension/
  manifest.json
  README.md
  .gitignore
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

`id` 使用小写字母、数字、点和连字符，发布后保持稳定，以便定位已安装扩展和用户配置。`projectFile` 是相对于清单的项目路径。`entryAssembly` 是相对于编译输出目录的 DLL 路径。分发预编译包时，省略 `projectFile`，在清单旁放置发布产物，此时 `entryAssembly` 相对于清单。省略 `entryType` 时，入口程序集必须只有一个实现 `ILauncherGoExtension` 的非抽象类。

`icon` 可填相对于清单的图片路径（例如 `assets/icon.png`），也可填 HTTPS 图片地址。将本地图片随扩展一同提交。扩展库和安装管理表使用同一个图标，省略或加载失败时显示 LauncherGo 图标。页面侧栏仍使用 `GetPages()` 中的 Lucide 图标名称。

宿主兼容旧名称 `launchergo-extension.json`。同一目录同时存在两种清单时优先使用 `manifest.json`。从本地安装时选择包含清单的单个扩展目录，从 Git 安装时将清单放在对应仓库的根目录。

在 `src/MyExtension.csproj` 中引用 SDK。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="LauncherGo.PluginSdk" Version="1.6.0" />
  </ItemGroup>
</Project>
```

## 构建和安装

Git 安装使用 `git`，编译源码需要支持 .NET 10 的 SDK。LauncherGo 安装目录下的 `extensions/packages` 包含 SDK 及其宿主依赖。本仓库的四个参考扩展通过 `plugins/Directory.Build.targets` 引用工作树中的 SDK，可以直接运行以下命令。

```powershell
dotnet build LauncherGo.slnx -c Release
dotnet test LauncherGo.Tests/LauncherGo.Tests.csproj -c Release --no-build
```

单独开发或发布扩展时，在扩展根目录创建以下 `NuGet.Config`，把本地包源改为启动器安装目录下的实际路径，再执行 `dotnet build src/MyExtension.csproj -c Release`。启动器的文件夹和 Git 安装流程会自动配置包源。

```xml
<configuration>
  <packageSources>
    <clear />
    <add key="LauncherGo" value="E:\LauncherGo\extensions\packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

在“扩展 → 扩展库 → 可安装”选择扩展并点击安装，或从标题栏导入本地目录、Git 仓库。在同一页的“已安装”标签中启用、重启或卸载。安装器复制所选扩展，在副本中发布到 `.launchergo-publish/`，验证后放入当前工作目录的 `extensions/<id>/`。标题旁的文件夹按钮可打开安装目录。修改开发源码后，卸载并重新导入即可测试新版。重启会重新加载已安装的副本。卸载保留 `extensions/data/<id>/` 中的配置。首次迁移旧版全局安装时，启用状态和扩展数据也会复制到当前工作目录。

扩展库从 GitHub 的 `3.0.0` 分支获取列表，再读取每个扩展目录的 `manifest.json`。维护列表时向 `extensions` 数组添加 `id` 和 `directory`，目录使用正斜杠，仓库根目录用空字符串。条目默认使用列表顶部的 `repository` 和 `branch`，也可以单独指定 HTTPS GitHub 仓库和分支。名称、版本、作者、描述和图标仅在扩展清单内填写。[列表文件](../plugins/catalog.json)

## 生命周期和页面

```csharp
using Avalonia.Controls;
using LauncherGo.PluginSdk;

namespace MyExtension;

public sealed class ServerToolsExtension : ILauncherGoExtension
{
    public IReadOnlyList<LauncherGoExtensionPage> GetPages() =>
        [new("overview", "服务器工具", "Server")];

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
            page.Children.Add(new TextBlock
            {
                Text = $"{instance.Name}: {(status.IsRunning ? "Running" : "Stopped")}",
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
        }
        return ExtensionLayout.Page(page);
    }
}
```

`StartAsync` 在扩展启用或启动器启动时调用。`StopAsync` 在扩展停用、重启或启动器退出时调用。安装器会为每个扩展创建独立的 `DataDirectory`。页面在扩展运行时出现在“扩展”二级侧栏中。`ILauncherGoExtensionUi.OpenDrawer` 和 `CloseDrawer` 可以调用启动器右侧抽屉来展示复杂配置。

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

`plugins/` 下的参考扩展目录 `lanchergo-qqbot`、`lanchergo-serverauth`、`lanchergo-gataway` 和 `lanchergo-servermap` 提供 QQ Bot、ServerAuth、TCP Gateway 和 Server Map。复杂设置使用右侧抽屉。清单中的扩展信息使用英文，界面可通过 `LauncherGoExtensionPage.ChineseTitle` 和 `ExtensionLayout.L` 提供中英文文本。Server Bridge 随启动器部署到每个实例，扩展可继续通过宿主桥接 API 获取数据。

扩展在 LauncherGo 进程内运行，`AssemblyLoadContext` 用于管理依赖和重载，不提供安全沙箱。只安装和启用可信来源的扩展。
