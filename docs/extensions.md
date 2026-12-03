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
  "entryAssembly": "MyExtension.dll",
  "entryType": "MyExtension.ServerToolsExtension",
  "projectFile": "src/MyExtension.csproj"
}
```

`id` 使用小写字母、数字、点和连字符，发布后保持稳定，以便定位已安装扩展和用户配置。`projectFile` 是相对于清单的项目路径。`entryAssembly` 是相对于编译输出目录的 DLL 路径。分发预编译包时，省略 `projectFile`，在清单旁放置发布产物，此时 `entryAssembly` 相对于清单。省略 `entryType` 时，入口程序集必须只有一个实现 `ILauncherGoExtension` 的非抽象类。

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
    <PackageReference Include="LauncherGo.PluginSdk" Version="1.2.0" />
  </ItemGroup>
</Project>
```

## 构建和安装

Git 安装使用 `git`，编译源码需要支持 .NET 10 的 SDK。LauncherGo 安装目录下的 `extensions/packages` 包含 SDK 及其宿主依赖。开发时可以直接打开扩展的 `.csproj`。以下 PowerShell 命令可从本仓库根目录构建并使用本地 SDK 编译 ServerAuth。

```powershell
dotnet build LauncherGo.App/LauncherGo.App.csproj -c Release
$feed = (Resolve-Path LauncherGo.App/bin/Release/net10.0/extensions/packages).Path
$project = "plugins/lanchergo-serverauth/src/ServerAuthExtension.csproj"
dotnet restore $project --source $feed --source https://api.nuget.org/v3/index.json
dotnet build $project -c Release --no-restore
```

在“扩展 → 扩展库”导入本地目录或 Git 仓库，然后在“已安装”中启用。安装器复制所选源码，在副本中发布到 `.launchergo-publish/`，验证后放入当前工作目录的 `extensions/<id>/`。扩展库标题旁的文件夹按钮可打开安装目录。修改开发源码后，卸载并重新导入即可测试新版。重启会重新加载已安装的副本。卸载保留 `extensions/data/<id>/` 中的配置。首次迁移旧版全局安装时，启用状态和扩展数据也会复制到当前工作目录。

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

宿主根据 `GetPages()` 显示侧栏入口和页面标题。在 `CreatePage` 中调用 `ui.AddPageAction("RefreshCw", "刷新")` 可在标题右侧添加图标按钮，返回的 Avalonia `Button` 支持绑定点击事件和设置启用状态。`ExtensionLayout.Page` 为正文提供垂直滚动，`Heading`、`Caption` 和 `Fields` 用于组织分节与表单。

设置抽屉使用 `ui.OpenDrawer(title, form, saveButton)`。将保存事件绑定到 `saveButton.Click`，保存成功后调用 `ui.CloseDrawer()`。宿主负责滚动表单、生成取消按钮、设置主按钮样式并将两个按钮固定在底部。只展示内容时使用两个参数的 `OpenDrawer(title, content)`。

使用 JSON 设置的扩展可以通过 `new ExtensionSettingsFile<MySettings>(api.DataDirectory, () => new MySettings())` 读写 `settings.json`。`LoadAsync()` 在文件缺失或 JSON 格式无效时返回默认配置，`SaveAsync(settings)` 在写入完成后替换原文件。

## 宿主 API

`ILauncherGoExtensionApi` 提供稳定的常用服务属性，也提供 `GetService<T>()` 访问启动器已注册的其他服务。

- 实例和服务器由 `Instances`、`Configurations`、`Servers` 提供，支持读取实例、获取玩家和状态、启停服务器及发送命令。
- 认证由 `Authentication` 提供，可读取和更新 ServerAuth 设置、管理玩家密码及模组状态。
- 服务器桥接由 `ServerBridge` 提供，支持查询、命令和事件订阅。扩展可订阅玩家和聊天事件，并将事件转发到自己的服务。
- 通知推送和 MCP 分别由 `Webhooks`、`Mcp` 提供。
- 网络服务由 `Frp`、`EasyTier` 提供。
- 自动化、模组、存档、更新、服务端包和本地传输由 `Automation`、`AutomationSettings`、`Mods`、`Saves`、`ModUpdates`、`ServerPackages`、`ServerTransport` 提供。
- `Log` 写入扩展日志页面。日志项包含时间、级别、扩展 ID 和消息。
- 自定义 HTTP 网关可在扩展生命周期内启动 ASP.NET Core 服务。项目需要添加 `Microsoft.AspNetCore.App` framework reference，并在 `StopAsync` 中停止服务。
- 地图和管理界面通过 `GetPages` 与 `CreatePage` 实现。页面可组合 Avalonia 控件并调用实例、玩家和桥接 API。

`plugins/` 下的参考扩展目录 `lanchergo-qqbot`、`lanchergo-serverauth`、`lanchergo-gataway`、`lanchergo-servermap` 和 `lanchergo-serverbridge` 已按此契约提供 QQ 机器人、认证、TCP 网关、地图 HTTP 服务和 ServerBridge 页面。每个目录都可以从“扩展库”按本地文件夹安装，也可以推送到 Git 仓库后按 Git 地址安装。复杂设置统一使用右侧抽屉，运行信息和事件输出写入扩展日志。

扩展在 LauncherGo 进程内运行，`AssemblyLoadContext` 用于管理依赖和重载，不提供安全沙箱。只安装和启用可信来源的扩展。
