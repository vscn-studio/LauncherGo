# LauncherGo QQ 机器人扩展

这是 LauncherGo 3.0 的独立 QQ/OneBot 扩展，迁移旧版 VS2QQ 的常用能力，不再占用主程序的机器人页面。

## 已实现

- OneBot 11 WebSocket 客户端、Access Token、断线自动重连和动作回包。
- 群消息和私聊消息接收，群消息转发到绑定实例。
- `/help`、`/send`、`/server status`、`/server players`、`/server start`、`/server stop`、`/bind`、`/myinfo`、`/tp` 和 `/modslist`。
- 按群绑定实例和管理员 QQ，ServerBridge 事件转发到 QQ 群。
- 扩展页面提供运行状态、实时日志和右侧配置抽屉。

## 安装

在“扩展 → 扩展库”导入本目录或 Git 仓库。根目录的 `manifest.json` 指向 `src/QQBotExtension.csproj`（LauncherGo.PluginSdk 1.2.0）。

开发时在 `src/Services/` 修改 OneBot 客户端、消息指令或事件订阅，在 `src/Views/` 修改页面和设置抽屉。`src/Configuration/BotSettings.cs` 定义 `extensions/data/qqbot/settings.json` 的格式。

启用扩展后，在页面中填写 OneBot WebSocket 地址、群号和实例绑定，再启动机器人。机器人运行在 LauncherGo 进程内，请只安装可信来源。

## 配置格式

实例绑定每行一个，格式为 `实例 ID=群号`。管理员 QQ 每行一个数字。群号为空时，机器人只接受管理员私聊命令。

旧版中依赖本地 SQLite 的玩家绑定、文件上传和复杂自定义卡片功能没有对应的宿主 SDK，本扩展保留命令和消息转发主流程，并将日志统一交给扩展日志页面。
