# Windows 发布与后台 Host

Windows x64 的安装版和便携版都使用系统的 x64 .NET 11 与 ASP.NET Core 11。LauncherGo.App 和 ServerHost 共用同一组运行时。只有开发启动器或编译源码扩展需要 .NET 11 SDK。

| 包 | 首次运行 |
| --- | --- |
| 联网安装版 | 安装器读取两个程序的 `runtimeconfig.json`，检查系统已有版本，按需下载并验证微软签名的运行时安装程序。 |
| 便携 ZIP | 完整解压并打开 `LauncherGo.App.exe`。缺少运行时时，Windows 会显示 .NET 安装窗口，选择下载后安装所需的 x64 运行时，再打开启动器。 |

运行 `dotnet --list-runtimes` 可检查 `Microsoft.NETCore.App 11.0.x` 和 `Microsoft.AspNetCore.App 11.0.x`。共享运行时通常位于 `C:\Program Files\dotnet\shared`，卸载启动器时保留。[微软 .NET 11 下载](https://dotnet.microsoft.com/download/dotnet/11.0)

从自包含版本覆盖升级时，安装器会清理启动器目录里旧的 `hostpolicy.dll`。便携版会在首次启动扩展时将它改名为 `hostpolicy.dll.launchergo-old`。如果旧版已出现 `Hostpolicy must be initialized`，可关闭启动器，用修复版覆盖安装，再启用之前启动失败的扩展。

## 本地打包

在 Windows x64 上安装 .NET 11 SDK、PowerShell 7 与 Inno Setup 6，从仓库根目录执行以下命令。Inno Setup 安装在其他目录时，用 `-IsccPath` 指定 `ISCC.exe`。

```powershell
./scripts/package-windows.ps1 -Version 3.0.2-pre.4
```

安装器写入 `artifacts/installer`，便携 ZIP 写入 `artifacts/portable`。在解压目录运行 `installer/Install-DotNetRuntimes.ps1 -PayloadRoot <解压目录> -CheckOnly` 可检查系统注册的运行时，返回 0 表示满足要求。[打包工作流](../.github/workflows/windows-packages.yml)

## 游戏运行时

ServerHost 是独立的后台进程，桌面窗口关闭后可继续托管游戏。创建实例和开服遵循游戏自带的 `runtimeconfig.json`，包括 Stratum 单文件发行包内嵌的配置。系统缺少声明的框架时，启动器会提示安装。只有缺少配置时才会弹窗选择已安装的 x64 .NET，所选版本用于这次启动及后续崩溃重启。服务器报告的采集环境会显示实际运行的 .NET 版本。
