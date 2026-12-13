# 首次开服

## 选择安装包

从 [GitHub Releases](https://github.com/vscn-studio/LauncherGo/releases/latest) 下载与你的系统匹配的 x64 安装包。

| 平台 | 安装方式 |
| --- | --- |
| [Windows 桌面](./windows-packaging.md) | 运行联网安装器，按提示安装运行时。使用便携 ZIP 时，完整解压后打开 `LauncherGo.App.exe`。 |
| [Linux 桌面](./linux-packaging.md) | 在 Debian 或 Ubuntu 安装桌面版 `.deb` 后运行 `launchergo`。使用便携包时，解压后运行 `./LauncherGo.App`。 |
| [Linux 命令行](./linux-cli.md) | 通过 SSH 安装独立的 CLI 包，运行 `launchergo-cli`。CLI 指南包含实例管理命令和 systemd 配置。 |

## 在桌面启动第一个实例

1. 打开 LauncherGo，按引导选择语言、外观和工作区。启动器会在这里保存下载的服务端版本和实例记录。
2. 在引导中下载当前系统的服务端，或导入已有的官方压缩包。也可以先完成引导，稍后打开「版本」操作。使用 Stratum 时，切换到「Stratum」选择构建。[Stratum 安装与实例管理](./stratum.md)
3. 打开「实例」，创建实例，填写名称并选择刚准备好的版本。按提示部署 Server Bridge，玩家可以使用原有客户端连接。
4. 在实例的「配置」中确认服务器名称、端口和世界设置，然后返回实例列表启动服务器。打开「控制台」查看启动日志和执行命令。

已有服务器可以在准备好匹配版本后，使用「导入服务端目录」选择含有 `serverconfig.json` 的数据目录。若从旧版启动器升级，请先按 [2.x 升级与回退步骤](https://github.com/vscn-studio/LauncherGo#upgrade-2x) 备份工作区和外部实例。
