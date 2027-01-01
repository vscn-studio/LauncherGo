# Developing LauncherGo extensions

[简体中文](./extensions.md) · **English**

An extension can add pages to LauncherGo, run a background service and work with individual Vintage Story instances. The 3.0.0 distribution includes the .NET 11 SDK contracts in `extensions/packages` beside the launcher. Extensions run inside the launcher process with the current user's permissions.

## Create an extension

Start with these files. Add `src/Views`, `src/Services` and `src/Configuration` as the project grows. An extension that needs code inside the game can ship a separate server mod, as Server Map does.

```text
MyExtension/
  manifest.json
  assets/icon.png             # Optional library icon
  src/
    MyExtension.csproj
    ServerToolsExtension.cs
```

Save this manifest at the root of the extension.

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

| Field | How the host uses it |
| --- | --- |
| `apiVersion`, `version` | LauncherGo 3.0.0 uses manifest API `1`. Set `version` to the version of your extension. |
| `id` | Use 2–64 characters. Start with a lowercase letter or digit. Later characters can include dots and hyphens. The final character cannot be a dot. The host reserves `data`, `packages` and `serverbridge`. Keep the ID stable so upgrades find existing settings. |
| `name`, `description`, `author`, `icon` | The library reads these from the manifest. Use English for the metadata. Supply a relative image path or HTTPS image URL for `icon`. The launcher icon is the fallback. |
| `projectFile` | Relative path from the manifest to the project. Omit this field when distributing a precompiled extension. |
| `entryAssembly`, `entryType` | In a source extension the DLL path is relative to the publish output. In a binary extension it is relative to the manifest. The entry class implements `ILauncherGoExtension` and has a public parameterless constructor. If the assembly has a single concrete implementation, `entryType` can be omitted. |

The host recognizes the older `launchergo-extension.json` name and gives `manifest.json` precedence. For a direct Git import place the manifest at the repository root. Catalog entries can point at a subdirectory.

Use the following project file for `src/MyExtension.csproj`.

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

## Build and install

Install the .NET 11 SDK to build from source. Standalone projects can restore the three SDK packages from a launcher installation. Put this `NuGet.Config` in the extension root, adjust the local path, then run `dotnet build ./src/MyExtension.csproj -c Release`. The installer's Git and folder import flows supply the local package source automatically.

```xml
<configuration>
  <packageSources>
    <clear />
    <add key="LauncherGo" value="C:\Tools\LauncherGo\extensions\packages" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

The extensions in this repository reference the SDK in the working tree through `plugins/Directory.Build.targets`. To build and test the repository, run these commands from its root.

```powershell
dotnet build LauncherGo.slnx -c Release
dotnet test LauncherGo.Tests/LauncherGo.Tests.csproj -c Release --no-build
```

1. Open **Extensions → Extension library → Available** and select an entry, or use the title bar to import a Git repository or the local folder containing `manifest.json`. Git and catalog imports require Git.
2. Open **Installed** and enable the extension. A source install builds in a copy of the source and places its output under `.launchergo-publish/`. The installed copy lives in the selected workspace at `extensions/<id>/`. The folder button beside the title opens the installation directory.
3. Use **Restart** to reload that installed copy. To test edited source, uninstall and import the folder again. User settings live in `extensions/data/<id>/` and survive uninstall. When importing an older global installation, LauncherGo copies enabled state and data to the workspace.

The online catalog reads the `3.0.0` branch. Add an `id` and `directory` to its `extensions` array. Use forward slashes in the directory and an empty string for the repository root. An entry inherits `repository` and `branch` from the catalog or can supply its own HTTPS GitHub repository and branch. Keep the display metadata in the extension manifest. [Catalog file](../plugins/catalog.json)

### Distribute a precompiled extension

From the example extension root, run these commands to publish into a sibling folder. Include the complete output, dependencies, native libraries, content files and manifest in the package. A user can extract it and import the folder without an SDK. If the package launches a separate worker process, supply its runtime or document the prerequisite.

```powershell
$packageDir = Join-Path (Split-Path -Parent $PWD.Path) 'ServerTools-package'
dotnet publish ./src/MyExtension.csproj -c Release -o $packageDir
if ($LASTEXITCODE -ne 0) { throw 'Extension publish failed' }
$manifest = Get-Content ./manifest.json -Raw | ConvertFrom-Json
$manifest.PSObject.Properties.Remove('projectFile')
$manifest | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $packageDir 'manifest.json') -Encoding utf8
if (Test-Path ./assets) { Copy-Item ./assets -Destination $packageDir -Recurse -Force }
```

For this example the package root contains both `manifest.json` and `MyExtension.dll`. To verify an upgrade, enable it, open its page, save a setting, restart it, then uninstall and reimport the package. The setting should still be available.

## Lifecycle and pages

Save this as `src/ServerToolsExtension.cs` to display instance names and their current running state.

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

The host calls `StartAsync` when enabling an extension or restoring an enabled extension at launch. `GetPages()` supplies the sidebar entries. Give each page a unique ID and a Lucide icon name. `CreatePage` receives the selected page ID. Use `ChineseTitle` and `ExtensionLayout.L` for Chinese and English labels.

`StopAsync` runs when disabling or restarting the extension, changing workspaces or shutting down. It can also run after a partial start. Cancel and await background work, dispose subscriptions, and release listeners, streams and child process handles. On a page, marshal control changes onto the Avalonia UI thread and release page-specific resources when the page is detached.

| Interface element | Host API |
| --- | --- |
| Title bar | Register each action once with `ui.AddPageAction(icon, label, action)`. The returned button exposes its enabled state. |
| Tabs and tables | `ExtensionLayout.IconTabs` creates localized, rounded tabs with Lucide icons. `ui.Table` takes column labels and widths, row values or controls, the index of the column that fills the remaining space, and an empty-state message. Use `ui.IconButton` and `ui.MenuButton` for row actions. |
| Settings and details | `ui.OpenForm(title, form, submit)` opens a right-hand form with fixed cancel and save buttons. Combine `Fields`, `Choice`, `Integer`, `PathField` and `EditableRows`. Use `ui.OpenDrawer` for details and `ui.ConfirmAsync` to confirm a destructive action. |
| Logs and polling | `ui.LogView()` displays this extension's `api.Log` records using the scheduler log layout. `RefreshWhileVisible` limits periodic updates to a visible page. |

`new ExtensionSettingsFile<MySettings>(api.DataDirectory, () => new MySettings())` stores `settings.json` in the extension's persistent folder. `LoadAsync()` returns defaults for a missing or invalid JSON file. `SaveAsync(settings)` replaces the file after writing the new contents.

## Host APIs

| Task | API |
| --- | --- |
| Manage instances | `Instances`, `Configurations` and `Servers` expose profiles, server configuration, status, players, start/stop and commands. `GetProfileDataDirectory(profile)` resolves the actual data location. |
| Work with players and events | `Authentication` exposes ServerAuth configuration, passwords and mod status. `ServerBridge` provides queries, commands and subscriptions. `GetBridgeEvents(profileId)` reads recorded events. `CanRelayText(sender, text)` applies the launcher's chat privacy filter. |
| Integrate services | `Webhooks` registers and publishes per-instance events. `Mcp` queries the running local MCP service. `Frp` and `EasyTier` expose network services. |
| Manage the server installation | `Automation`, `AutomationSettings`, `Mods`, `ModUpdates`, `Saves`, `ServerPackages` and `ServerTransport` cover scheduled tasks, mods, backups, server packages and local transport. |
| Read a performance report | Resolve `IServerReportService` using `api.GetService<IServerReportService>()`. Call `ListReports(profile)` for saved reports, `ReadAsync(path, token)` for JSON/GZip, or `CaptureAsync(profile, profilerSeconds, token)` for a new report. Pass `null` for the sampling duration to capture a health report. |
| Manage workers | `LauncherGo.PluginSdk.Hosting.BackgroundHostFiles` supports locks, heartbeats and process identity checks. `EmbeddedModIdentity` verifies mod metadata and installation names. For an ASP.NET Core worker, reference `Microsoft.AspNetCore.App` in its project and stop the service in `StopAsync`. |

The contracts specify parameter types, return values and cancellation. [SDK entry points](../LauncherGo.PluginSdk/ExtensionContracts.cs) · [Service interfaces](../LauncherGo.Abstractions/Services) · [Report service](../LauncherGo.Abstractions/Services/IServerReportService.cs)

### Publish an instance event

Replace the example's `StartAsync` and `StopAsync` with the following members. Call `PublishCheck` with the actual instance ID after your check completes. The host uses the registration callback to decide which instances can subscribe in the network hook editor.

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

Prefix event IDs with the extension ID and provide both English and Chinese labels. For an event originating in the game bridge, `FromServerBridge = true` also checks the instance's bridge event settings. Publish each occurrence once. [Network hook contract](../LauncherGo.Abstractions/Services/IInstanceHookService.cs) · [ServerAuth example](../plugins/lanchergo-serverauth/src/ServerAuthExtension.cs)

### Subscribe to the bridge or query MCP

- `api.ServerBridge.SubscribeAsync(profile, options, handler, token)` returns a subscription. For chat, select `Events = ["chat"]` and `StartFromLatest = true`. Check `api.CanRelayText(sender, text)` before relaying a message. Keep a separate subscription per instance and `await subscription.DisposeAsync()` when switching instances or stopping. [Subscription contract](../LauncherGo.Domains/Models/ServerBridgeModels.cs)
- `await api.Mcp.QueryInstanceToolAsync("instance_status", profile.Id, token)` reads the instance status. `list_mods` is also available. Handle a `null` result, connection errors and cancellation. The host manages the local MCP connection and access token. [MCP contract](../LauncherGo.Abstractions/Services/IMcpService.cs)

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Import shows the wrong extension or cannot find the manifest | Select the individual extension folder containing `manifest.json`. For catalog entries in a monorepo, check `directory`. |
| The build cannot find the SDK package or target `net11.0` | Use `dotnet --list-sdks` to check for an 11.x SDK. Inspect the launcher installation's `extensions/packages` directory for the 3.0.0 PluginSdk, Abstractions and Domains packages. |
| The extension has no page | Enable it under **Installed** and open **Extensions → Logs**. Check the DLL, entry type, public parameterless constructor and page ID. Reimport the source folder after editing it. |
| Restart or uninstall reports a locked file | Inspect the extension's stop errors and check that workers, file streams and listeners were released. Store settings under `api.DataDirectory`. |

Working extensions in this repository cover authentication, per-instance chat, a web map, multi-backend routing and modpack publishing. [ServerAuth](../plugins/lanchergo-serverauth) · [QQ Bot](../plugins/lanchergo-qqbot) · [Server Map](../plugins/lanchergo-servermap) · [TCP Gateway](../plugins/lanchergo-gataway) · [MVL Modpack](../plugins/lanchergo-mvlmodpack)
