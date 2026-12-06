# Linux x64 安装与打包

[English](#english)

## 安装和运行

LauncherGo 3.0.0 提供面向 x86_64、glibc 和 X11 桌面的 Linux 包。Wayland 桌面可通过 XWayland 运行。启动器和 ServerHost 共用系统 x64 .NET 11 和 ASP.NET Core 11。两个包都包含 ServerHost、内置模组和扩展 SDK 包。只有编译源码扩展或开发启动器时需要另装 .NET 11 SDK。

| 格式 | 运行方式 |
| --- | --- |
| Debian / Ubuntu `.deb` | 从下载目录执行 `sudo apt install ./launchergo_3.0.1~pre.4_amd64.deb`，在应用菜单打开 LauncherGo 或运行 `launchergo`。程序位于 `/opt/launchergo`。 |
| 便携版 `.tar.gz` | 执行 `tar -xzf LauncherGo-portable-3.0.1-pre.4-linux-x64.tar.gz`，然后运行 `./LauncherGo-portable-3.0.1-pre.4-linux-x64/LauncherGo.App`。完整保留解压目录及文件执行权限。 |

便携版需要系统的 ICU、OpenSSL 3、zlib、X11/XRender、fontconfig、FreeType 及字体。Debian 包通过 APT 安装桌面所需的原生库，.NET 运行时列为 `Suggests`，可选择下面的安装方式。两个包在缺少运行时时通过 Zenity、KDialog 或 xmessage 弹出安装提示，无桌面时在终端输出安装命令和下载地址。导出含中文字形的 PDF 时可安装 `fonts-droid-fallback`。在线安装扩展或从 Git 安装需要 Git。按常规账户运行桌面程序，用户数据默认位于 `${XDG_DATA_HOME:-$HOME/.local/share}/LauncherGo`。

在「版本」下载服务端，或导入官方的 `vs_server_linux-x64_<版本>.tar.gz`。创建实例时选择该版本，启动后可从操作列打开服务器报告。后台 Host 支持桌面退出后继续开服。重新打开 LauncherGo 即可重新连接。Linux 的生命周期脚本使用 Bash 和 `.sh` 文件。

## 安装 .NET 11 运行时

选择一种来源安装 x64 的 ASP.NET Core 11。下列命令会一并安装 .NET 11 运行时。

| 来源 | 运行 LauncherGo 和 ServerHost | 编译源码扩展时加装 |
| --- | --- | --- |
| Debian / Ubuntu APT | `sudo apt install aspnetcore-runtime-11.0` | `sudo apt install dotnet-sdk-11.0` |
| Snap | `sudo snap install aspnetcore-runtime-110` | `sudo snap install dotnet-sdk-110` |
| Arch Linux / AUR | `paru -S aspnet-runtime-bin` | `paru -S dotnet-sdk-bin` |

Ubuntu 24.04 若找不到 APT 包，可启用 `ppa:dotnet/backports` 或使用 Snap。两个 LauncherGo 包都能直接使用 Snap 挂载的运行时，即使终端里没有 `dotnet` 命令。Arch 使用便携包，选择 AUR 的 11.0.x 版本，解压后运行 `./LauncherGo.App`。[Snap 运行时](https://snapcraft.io/aspnetcore-runtime-110) · [AUR 运行时](https://aur.archlinux.org/packages/aspnet-runtime-bin)

安装后重新打开启动器。自定义安装目录可通过 `DOTNET_ROOT_X64` 或 `DOTNET_ROOT` 指定，前者优先。启动器会验证所选目录的两个框架，ServerHost 继承同一运行时目录。

游戏进程会单独查找其 `runtimeconfig.json` 声明的框架。例如，运行 Vintage Story 1.22.7 还需安装 x64 .NET 10 运行时。APT 可用 `sudo apt install dotnet-runtime-10.0`，Snap 可用 `sudo snap install dotnet-runtime-100`。若游戏缺少运行时配置文件，首次启动该进程时可以从弹窗选择已安装的版本。

## 升级与卸载

「更新」会选择当前安装方式的包，下载并校验后打开文件夹。更新前正常停服并退出启动器。Debian 安装执行 `sudo apt install ./新版文件名.deb`，便携版解压到新目录。卸载 Debian 版执行 `sudo apt remove launchergo`，便携版可移除原程序目录。工作区与程序目录分开保存，备份时也请包含自定义实例目录。

## 本地构建

在 Linux x86_64 上安装 .NET 11 SDK、Bash、GNU tar 和 `dpkg-deb`。从仓库根目录运行以下命令。可用第二个参数指定输出目录。

```bash
dotnet build LauncherGo.slnx -c Release
dotnet test LauncherGo.slnx -c Release --no-build
bash scripts/package-linux.sh
dpkg-deb -f artifacts/linux/launchergo_3.0.1~pre.4_amd64.deb Package Version Architecture
tar -tzf artifacts/linux/LauncherGo-portable-3.0.1-pre.4-linux-x64.tar.gz | head
```

推送版本标签或手动运行 **Build Linux packages** 会生成两个独立的 GitHub Actions 附件。**Publish Release** 工作流在 Linux 构建成功后将它们与 Windows 发布包附到同一个版本。[Linux 构建](../.github/workflows/linux-packages.yml) · [版本发布](../.github/workflows/publish-release.yml)

## English

LauncherGo targets x86_64 Linux desktops with glibc and X11 or XWayland. The launcher and ServerHost share the system x64 .NET 11 and ASP.NET Core 11 runtimes. Each download includes the server host, embedded mods and extension SDK packages. Install a .NET 11 SDK for source extensions and Git for catalog or repository installs.

- **Debian or Ubuntu**. Run `sudo apt install ./launchergo_3.0.1~pre.4_amd64.deb`, then open LauncherGo from the desktop menu or run `launchergo`. APT installs native desktop libraries. The .NET runtimes are listed under `Suggests`, so you can use APT or Snap to install them. The application lives under `/opt/launchergo`.
- **Portable**. Run `tar -xzf LauncherGo-portable-3.0.1-pre.4-linux-x64.tar.gz`, then `./LauncherGo-portable-3.0.1-pre.4-linux-x64/LauncherGo.App`. Keep the directory together with its executable permissions. If a runtime is missing, Zenity, KDialog or xmessage displays the installation prompt. Headless launches print the download URL. The desktop needs ICU, OpenSSL 3, zlib, X11, XRender, fontconfig, FreeType and system fonts. For Chinese PDF export, install `fonts-droid-fallback`.
- **Run a server**. In Versions, download the server or import `vs_server_linux-x64_<version>.tar.gz`. Create and start an instance using that version. Open its report from the instance row. The workspace defaults to `${XDG_DATA_HOME:-$HOME/.local/share}/LauncherGo`.
- **Upgrade**. The updater downloads the matching package and opens its folder. Stop the servers and quit the launcher. Install the new Debian file with `sudo apt install ./<filename>.deb` or extract the portable archive to a new directory. Uninstall with `sudo apt remove launchergo` or remove the portable program directory. Back up your workspace and any external instance directories separately.
- **Package locally**. On x86_64 Linux, install the .NET 11 SDK, Bash, GNU tar and `dpkg-deb`. Run `bash scripts/package-linux.sh` from the repository root to build the project version. Both files are written to `artifacts/linux/`. An optional second argument sets the output directory.

### Install .NET 11

Choose one x64 ASP.NET Core 11 package. Each command also installs the .NET 11 runtime.

| Source | Run LauncherGo and ServerHost | Add for building source extensions |
| --- | --- | --- |
| Debian / Ubuntu APT | `sudo apt install aspnetcore-runtime-11.0` | `sudo apt install dotnet-sdk-11.0` |
| Snap | `sudo snap install aspnetcore-runtime-110` | `sudo snap install dotnet-sdk-110` |
| Arch Linux / AUR | `paru -S aspnet-runtime-bin` | `paru -S dotnet-sdk-bin` |

Both LauncherGo packages can use the mounted Snap runtime even when there is no `dotnet` command on your shell's `PATH`. On Arch, choose the 11.0.x AUR packages, extract the portable archive and run `./LauncherGo.App`. [Snap runtime](https://snapcraft.io/aspnetcore-runtime-110) · [AUR runtime](https://aur.archlinux.org/packages/aspnet-runtime-bin)

Reopen LauncherGo after installation. For a custom directory, set `DOTNET_ROOT_X64` or `DOTNET_ROOT`. The architecture-specific variable takes precedence. The launcher verifies both frameworks in the selected directory and passes it to ServerHost.

The game resolves the frameworks in its own `runtimeconfig.json`. Vintage Story 1.22.7 also needs the x64 .NET 10 runtime. Use `sudo apt install dotnet-runtime-10.0` for APT or `sudo snap install dotnet-runtime-100` for Snap. If the game has no runtime configuration, a dialog lets you choose an installed version for that launch.
