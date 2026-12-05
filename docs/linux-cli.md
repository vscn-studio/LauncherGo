# Linux x64 命令行与 systemd

[English](#english)

CLI 适用于无图形界面的 x86_64 Linux 服务器。程序和 ServerHost 共用系统的 .NET 11 与 ASP.NET Core 11。Debian/Ubuntu 可执行 `sudo apt install aspnetcore-runtime-11.0`，Snap 可执行 `sudo snap install aspnetcore-runtime-110`，Arch 可执行 `paru -S aspnet-runtime-bin` 并确认包含 11.0。编译源码扩展时还需 .NET 11 SDK。[运行时安装说明](./linux-packaging.md)

## 安装

在 Debian/Ubuntu 的下载目录运行以下命令。

```sh
sudo apt install ./launchergo-cli_3.0.1~pre.3_amd64.deb
launchergo-cli --version
```

便携包可直接解压运行。以下命令在当前用户下安装，并为 systemd 指定程序的绝对路径。

```sh
mkdir -p "$HOME/.local/opt" "$HOME/.local/bin" "$HOME/.config/systemd/user"
tar -xzf LauncherGo-cli-3.0.1-pre.3-linux-x64.tar.gz -C "$HOME/.local/opt"
dir="$HOME/.local/opt/LauncherGo-cli-3.0.1-pre.3-linux-x64"
ln -sfn "$dir/launchergo-cli" "$HOME/.local/bin/launchergo-cli"
sed 's|^ExecStart=.*|ExecStart="%h/.local/bin/launchergo-cli" serve|' \
    "$dir/launchergo-cli.service" > "$HOME/.config/systemd/user/launchergo-cli.service"
export PATH="$HOME/.local/bin:$PATH"
```

## 工作区与后台服务

默认使用当前账户的桌面版工作区，首次运行的默认目录是 `${XDG_DATA_HOME:-$HOME/.local/share}/LauncherGo`。终端与服务应使用同一个 Linux 账户。同一工作区只运行一个负责计划任务和扩展的管理器，使用 CLI 常驻服务前请先退出该工作区的桌面启动器。

要指定其他工作区，可在当前终端和用户服务中设置相同的绝对路径。下面的命令适用于首次配置。已有 `environment` 文件时请编辑其中的对应值。

```sh
export LAUNCHERGO_WORKSPACE="$HOME/LauncherGo"
mkdir -p "$HOME/.config/launchergo-cli"
printf 'LAUNCHERGO_WORKSPACE="%s"\n' "$LAUNCHERGO_WORKSPACE" > "$HOME/.config/launchergo-cli/environment"
systemctl --user daemon-reload
systemctl --user enable --now launchergo-cli.service
launchergo-cli service status
journalctl --user -u launchergo-cli.service -f
```

以后新开终端也需导出同一变量，或使用 `launchergo-cli --workspace "$HOME/LauncherGo" instance list`。独立工作区的首选项保存在该目录的 `.launchergo-cli/preferences.json`，现有桌面工作区沿用桌面首选项。希望机器开机后即可启动服务并在退出 SSH 后继续运行时，执行 `sudo loginctl enable-linger "$(id -un)"`。

也可在终端运行 `launchergo-cli serve`。常驻管理器加载已有的自启动配置、计划任务、网络钩子和已启用的扩展。相同工作区的命令通过本机当前用户的命名管道送到管理器。没有常驻服务时，实例、模组、备份等命令可以单次执行。扩展、MCP 和计划任务需要常驻服务。

## 管理实例

```sh
launchergo-cli package import ./vs_server_linux-x64_1.22.7.tar.gz
launchergo-cli instance create survival 1.22.7
launchergo-cli instance autostart survival on
launchergo-cli instance start survival
launchergo-cli instance status survival
launchergo-cli instance command survival /list
launchergo-cli logs survival 30
launchergo-cli mods list survival
launchergo-cli backup survival
launchergo-cli instance stop survival
```

- 通过 `instance import /path/to/data 1.22.7` 接管含 `serverconfig.json` 的原版实例目录。命令接受实例 ID 或唯一名称，文件相对路径从调用者的当前目录解析。完整命令见 `launchergo-cli --help`。
- 游戏优先遵循服务端自己的 `runtimeconfig.json`，请安装游戏要求的运行时。仅在缺少配置时才需要选择。交互终端会提示选择，脚本可传 `--runtime <已安装的完整版本号>`，无人值守自启动可在服务环境文件里设置 `LAUNCHERGO_GAME_RUNTIME`。用 `dotnet --list-runtimes` 查看已安装版本。
- 在线备份通过游戏的 `/genbackup` 提交请求，命令返回时可以在实例日志查看备份完成情况。停服备份直接返回备份路径。
- `systemctl --user restart launchergo-cli` 会重启管理器并接管原有游戏和 FRP 进程。单独停止管理器也会保留这些进程，计划任务与进程内扩展会暂停。需要完整关服时，先对相应实例执行 `instance stop`，对网络服务执行 `frp stop`、`easytier stop` 等命令，再执行 `systemctl --user disable --now launchergo-cli`。
- 更新 Debian 包后执行 `systemctl --user daemon-reload` 和 `systemctl --user restart launchergo-cli`。便携版先解压到新版本目录，更新 `~/.local/bin/launchergo-cli` 的符号链接，再重启用户服务。工作区可继续使用。

在 x86_64 Linux 上从源码打包，运行 `bash scripts/package-linux.sh 3.0.1-pre.3 "" cli`。两个附件输出到 `artifacts/linux-cli/`。

## 作为远程主机

启动 systemd 用户服务后，运行以下命令开启 Agent 并查看配对密钥。将 `192.168.1.10` 换成本机可供控制端访问的 IP。

```sh
launchergo-cli agent start 192.168.1.10 18766 manage
launchergo-cli agent key
```

在桌面启动器进入「实例 → 添加远程连接」，输入 `https://192.168.1.10:18766` 和配对密钥。将 `manage` 换成 `readonly` 可限制为查看状态、日志和模组。运行 `agent status` 查看状态，`agent rotate` 更换密钥，`agent stop` 关闭监听并取消随管理器启动。更改监听设置前先停止 Agent。

使用 `launchergo-cli agent start 192.168.1.10 18766 hosting` 开启完全托管，再执行 `launchergo-cli agent key` 获取托管密钥。控制端可管理服务端包、已安装的实例版本、实例及世界配置、模组、存档备份、自动启动和计划任务，也可管理 Linux 主机上的 FRP、EasyTier 和扩展。计划任务使用主机的时区。停服后可移除实例登记，主机保留原有文件和存档。旧的只读和实例管理密钥保留原权限。

## English

The Linux x64 CLI runs on headless glibc servers. Install the x64 .NET 11 and ASP.NET Core 11 runtimes using APT, Snap or paru. Add the .NET 11 SDK to build source extensions. Install the Debian package with `sudo apt install ./launchergo-cli_3.0.1~pre.3_amd64.deb`, or follow the portable installation commands above. The archive includes the user unit. [Runtime installation](./linux-packaging.md#install-net-11)

Run `systemctl --user daemon-reload` and `systemctl --user enable --now launchergo-cli` as the account that owns the workspace. Enable lingering with `sudo loginctl enable-linger "$(id -un)"` for boot and logout persistence. Inspect the service with `launchergo-cli service status` and `journalctl --user -u launchergo-cli`. Run `launchergo-cli serve` to manage it in the foreground.

The CLI defaults to the desktop workspace for the same account. For a separate workspace, set `LAUNCHERGO_WORKSPACE` to its absolute path both in your shell and in `~/.config/launchergo-cli/environment`, or pass `--workspace DIR` to individual commands. Use one desktop or headless manager per workspace to run schedules and extensions. Local commands connect to that workspace’s manager when it is running. Relative paths resolve from the caller’s directory.

Use the instance commands above or run `launchergo-cli --help` for the full list. The game follows its own runtime configuration. If that file is missing, choose an installed runtime at the terminal, pass `--runtime VERSION` before the command, or configure `LAUNCHERGO_GAME_RUNTIME` in the unit’s environment file. An online backup submits the game’s backup command. An offline backup returns the resulting path.

Restarting the unit preserves running game and FRP processes. Stopping the manager suspends schedules and in-process extensions. To stop the game and tunnels too, stop them from the CLI before stopping the unit. After upgrading the package, run `systemctl --user daemon-reload` and `systemctl --user restart launchergo-cli`.

To pair a desktop client, run `launchergo-cli agent start 192.168.1.10 18766 manage` with the host's listening IP, then `launchergo-cli agent key`. Enter the HTTPS address and key under **Instances → Add remote connection**. Use `readonly` to share status, logs and mods only. Choose `hosting` for instance provisioning, configuration, mods, backups, autostart, schedules, FRP, EasyTier and extensions. Stop the Agent before changing modes and copy the hosting key to each controller that needs it. Existing keys retain their previous access. The Agent resumes with the manager. `agent rotate` revokes previous keys and `agent stop` disables the listener.
