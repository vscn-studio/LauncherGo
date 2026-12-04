# Linux x64 安装与打包

[English](#english)

## 安装和运行

LauncherGo 3.0.0 提供面向 x86_64、glibc 和 X11 桌面的 Linux 包。Wayland 桌面可通过 XWayland 运行。两个包都包含 .NET 11、ASP.NET Core 11、ServerHost、内置模组和扩展 SDK 包。只有编译源码扩展或开发启动器时需要另装 .NET 11 SDK。

| 格式 | 运行方式 |
| --- | --- |
| Debian / Ubuntu `.deb` | 从下载目录执行 `sudo apt install ./launchergo_3.0.0_amd64.deb`，在应用菜单打开 LauncherGo 或运行 `launchergo`。程序位于 `/opt/launchergo`。 |
| 便携版 `.tar.gz` | 执行 `tar -xzf LauncherGo-portable-3.0.0-linux-x64.tar.gz`，然后运行 `./LauncherGo-portable-3.0.0-linux-x64/LauncherGo.App`。完整保留解压目录及文件执行权限。 |

便携版需要系统的 ICU、OpenSSL 3、zlib、X11/XRender、fontconfig、FreeType 及字体。Debian 包会通过 APT 安装依赖。导出含中文字形的 PDF 时可安装 `fonts-droid-fallback`。在线安装扩展或从 Git 安装需要 Git。按常规账户运行桌面程序，用户数据默认位于 `${XDG_DATA_HOME:-$HOME/.local/share}/LauncherGo`。

在「版本」下载服务端，或导入官方的 `vs_server_linux-x64_<版本>.tar.gz`。创建实例时选择该版本，启动后可从操作列打开服务器报告。后台 Host 支持桌面退出后继续开服。重新打开 LauncherGo 即可重新连接。Linux 的生命周期脚本使用 Bash 和 `.sh` 文件。

## 升级与卸载

「更新」会选择当前安装方式的包，下载并校验后打开文件夹。更新前正常停服并退出启动器。Debian 安装执行 `sudo apt install ./新版文件名.deb`，便携版解压到新目录。卸载 Debian 版执行 `sudo apt remove launchergo`，便携版可移除原程序目录。工作区与程序目录分开保存，备份时也请包含自定义实例目录。

## 本地构建

在 Linux x86_64 上安装 .NET 11 SDK、Bash、GNU tar 和 `dpkg-deb`。从仓库根目录运行以下命令。可用第二个参数指定输出目录。脚本从当前 SDK 的安装目录复制稳定的 11.0 运行时。

```bash
dotnet build LauncherGo.slnx -c Release
dotnet test LauncherGo.slnx -c Release --no-build
bash scripts/package-linux.sh 3.0.0
dpkg-deb -f artifacts/linux/launchergo_3.0.0_amd64.deb Package Version Architecture
tar -tzf artifacts/linux/LauncherGo-portable-3.0.0-linux-x64.tar.gz | head
```

推送版本标签或手动运行 **Build Linux packages** 会生成两个 GitHub Actions 附件文件。**Publish Release** 工作流在 Linux 构建成功后将它们与 Windows 发布包附到同一个版本。[Linux 构建](../.github/workflows/linux-packages.yml) · [版本发布](../.github/workflows/publish-release.yml)

## English

LauncherGo targets x86_64 Linux desktops with glibc and X11 or XWayland. Both packages include .NET 11, ASP.NET Core 11, the server host, embedded mods and extension SDK packages. Install a .NET 11 SDK for source extensions and Git for catalog or repository installs.

- **Debian or Ubuntu**. Run `sudo apt install ./launchergo_3.0.0_amd64.deb`, then open LauncherGo from the desktop menu or run `launchergo`. The application lives under `/opt/launchergo`.
- **Portable**. Run `tar -xzf LauncherGo-portable-3.0.0-linux-x64.tar.gz`, then `./LauncherGo-portable-3.0.0-linux-x64/LauncherGo.App`. Keep the directory together with its executable permissions. The desktop needs ICU, OpenSSL 3, zlib, X11, XRender, fontconfig, FreeType and system fonts. For Chinese PDF export, install `fonts-droid-fallback`.
- **Run a server**. In Versions, download the server or import `vs_server_linux-x64_<version>.tar.gz`. Create and start an instance using that version. Open its report from the instance row. The workspace defaults to `${XDG_DATA_HOME:-$HOME/.local/share}/LauncherGo`.
- **Upgrade**. The updater downloads the matching package and opens its folder. Stop the servers and quit the launcher. Install the new Debian file with `sudo apt install ./<filename>.deb` or extract the portable archive to a new directory. Uninstall with `sudo apt remove launchergo` or remove the portable program directory. Back up your workspace and any external instance directories separately.
- **Package locally**. On x86_64 Linux, install the .NET 11 SDK, Bash, GNU tar and `dpkg-deb`. Run `bash scripts/package-linux.sh 3.0.0` from the repository root. Both files are written to `artifacts/linux/`. An optional second argument sets the output directory.
