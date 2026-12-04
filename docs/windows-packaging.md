# Windows 发布与后台 Host

3.0.0 的官方 Windows x64 包有两种。安装目录放程序和 SDK 包，工作区放服务器、实例及扩展数据。

| 包 | LauncherGo.App | ServerHost | 游戏进程 |
| --- | --- | --- | --- |
| 联网安装版 | 自包含 | 依赖系统 .NET 11 和 ASP.NET Core 11 | 使用系统 x64 .NET 11 |
| 便携版 | 自包含单文件 | 自包含单文件 | 使用包内的 `game-runtime` |

安装器从 ServerHost 的 `runtimeconfig.json` 读取最低版本，并安装匹配的微软稳定补丁版本。下载来源、SHA512 和 Microsoft Authenticode 签名验证失败均会中止安装。不安装 Windows Desktop Runtime。已满足要求时无需下载。共享运行时通常位于 `C:\Program Files\dotnet\shared`，卸载 LauncherGo 时保留。

## 本地复现便携发布

在安装了 x64 .NET 11 SDK 的 Windows 环境中，从仓库根目录执行。运行时复制脚本从当前 `dotnet.exe` 所在目录选取稳定版 11.0 补丁。发布目录需一并包含主程序、ServerHost、内置模组、SDK 包和许可证。

```powershell
$out = Join-Path $PWD 'artifacts/publish/portable'
dotnet publish ./LauncherGo.App/LauncherGo.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:LauncherGoHostSelfContained=true -p:LauncherGoHostPublishSingleFile=true -o $out
./scripts/copy-game-runtime.ps1 -PublishDirectory $out
$dotnetDir = Split-Path -Parent (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source
Copy-Item (Join-Path $dotnetDir 'LICENSE.txt'), (Join-Path $dotnetDir 'ThirdPartyNotices.txt') -Destination $out -Force
./scripts/verify-embedded-licenses.ps1 -OutputRoot $out
& (Join-Path $out 'game-runtime/dotnet.exe') --list-runtimes
```

联网安装版的主程序使用 `--self-contained true`，两个 Host 发布属性都设为 `false`。可在 Windows 上运行 `installer/Install-DotNetRuntimes.ps1 -PayloadRoot <发布目录> -CheckOnly` 检查系统运行时。返回码 0 表示满足要求，1 表示需要安装，检查模式不会下载运行时。[打包工作流](../.github/workflows/windows-packages.yml)

## 开服时的运行时选择

- ServerHost 是独立的后台进程，桌面窗口关闭后可继续托管游戏。框架依赖版启动前检查系统运行时。地图和网关的工作进程随对应扩展提供。
- 创建实例生成配置、启动和崩溃重启都使用 `dotnet exec --fx-version 11.0.<补丁> VintagestoryServer.dll`。优先选择程序旁 `game-runtime` 中的最新稳定 11.0.x，再查系统 x64 安装。缓存中的 ServerHost 会收到原启动器目录，因此能找到便携运行时。游戏的 `runtimeconfig.json` 可继续由多个实例共用。
- 验证实际加载的版本时，可启动一个测试实例，打开服务器报告，查看采集环境中的 .NET Runtime。源码扩展还需要 SDK，便携包所带的游戏运行时仅用于运行游戏。
