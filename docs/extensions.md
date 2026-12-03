# LauncherGo 扩展开发

LauncherGo 扩展使用 .NET 10。扩展可以提供启动与停止逻辑、一个或多个 LauncherGo 页面，以及自己的数据目录。扩展 API 包随启动器发布，清单文件固定命名为 `launchergo-extension.json`。

## 项目结构

一个可从 Git 安装并在安装时编译的扩展仓库可以采用以下结构：

```text
MyExtension/
  launchergo-extension.json
  MyExtension.csproj
  MyExtension.cs
```

清单示例：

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
  "projectFile": "MyExtension.csproj"
}
```

`id` 只能使用小写字母、数字、点和连字符。`projectFile` 是相对于仓库根目录的 `.csproj` 路径。提供它时，安装器会执行 `dotnet publish`，并从发布目录加载 `entryAssembly`。省略它时，入口 DLL 和依赖文件应直接放在清单所在目录。省略 `entryType` 时，入口程序集必须只有一个实现 `ILauncherGoExtension` 的非抽象类。

项目引用随启动器提供的 SDK 包：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="LauncherGo.PluginSdk" Version="1.1.0" />
  </ItemGroup>
</Project>
```

安装器使用启动器自带的 NuGet 源还原 LauncherGo SDK，从 NuGet.org 还原其他依赖。Git 安装需要 `git`，源码编译需要 .NET 10 SDK。预编译扩展只需提供清单、入口 DLL 和依赖文件。

安装器将仓库或文件夹复制到当前工作目录，验证成功后从 `extensions/<id>/` 加载。扩展的持久化数据放在 `extensions/data/<id>/`。“扩展库”显示安装位置，可直接打开目录。首次使用新版本时，启动器将旧版全局目录中的有效安装、启用状态和扩展数据复制到当前工作目录，保留原始文件。之后各工作目录独立管理扩展。

## 生命周期和页面

```csharp
using Avalonia.Controls;
using LauncherGo.PluginSdk;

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

宿主根据 `GetPages()` 显示侧栏入口和页面标题。在 `CreatePage` 中调用 `ui.AddPageAction("RefreshCw", "刷新")` 可在标题右侧添加图标按钮，返回的 Avalonia `Button` 支持绑定点击事件和设置启用状态。`ExtensionLayout.Page` 为正文提供垂直滚动，`Heading`、`Caption` 和 `Fields` 用于组织分节与表单。将表单传给 `OpenDrawer` 即可在抽屉中滚动。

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
