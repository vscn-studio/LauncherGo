# QQ Bot extension changelog

## 3.0.8

### 调整

- QQ Bot 可接收 Discourse 签名网络钩子和带 Bearer 密钥的通用 POST，并将通知以纯文本发送到配置的 QQ 群。每个连接可在「入站 Webhook」中设置监听地址、端口、目标群和密钥。
- 蓝图生成指令改为 `/buildprint <细节程度> <游戏版本号> <提示词>`。移除新用户自动赠送积分。管理员可在「AI建筑积分」页面以多行文本添加兑换码，并在用户表格输入并保存新余额。
- 用户和兑换码记录以表格展示，兑换码只由启动器积分页面创建，记录显示使用者和兑换时间。用户私聊 `/buildprint code <兑换码>` 兑换。
- AI 设置新增「启用 AI 建筑」开关，可关闭蓝图生成而保留积分兑换。

### Changed

- QQ Bot can receive signed Discourse webhooks and generic POST requests with Bearer authentication. Configure the listen address, port, secret and destination QQ group under **Incoming webhook** to forward notifications as plain text.
- Rename the blueprint command to `/buildprint <detail> <version> <prompt>`. Remove automatic credit grants. Administrators can add redemption codes in a multiline field and enter and save new balances in the user table.
- Display account and redemption-code history in tables. Codes are created only in the launcher credits page. The code table shows redeemer and redemption time. Users redeem with `/buildprint code <code>` in a private chat.
- Add an **Enable AI building** setting to disable blueprint generation while leaving credit redemption enabled.

## 3.0.7

### 新增

- 私聊 `/aibuild <细节程度1-10> <游戏版本号> <提示词>` 可生成原版方块 `.vsbp`，把蓝图和可直接打开的静态 HTML 预览页打包成 ZIP 并发回私聊。
- 生成结果依版本内置注册表校验方块 ID、朝向、尺寸、操作和材料上限。HTML 可加载本机游戏资源目录显示纹理和方块形状。
- 新增 QQ 号绑定积分、每个账号 3 个初始积分、失败退款、SQLite 持久化及一次性兑换码。扩展页提供「AI建筑积分」，管理员可创建兑换码。

### Added

- Generate a vanilla-block `.vsbp` by privately sending `/aibuild <detail 1-10> <game version> <prompt>`. The bot returns a ZIP containing the blueprint and a static HTML preview that opens directly after extraction.
- Validate block IDs against the selected bundled game registry. The local preview can load shapes and textures from the user's game assets directory.
- Add QQ-linked credits, 3 initial credits per account, refunds for failed requests, SQLite persistence and one-time redemption codes. The extension page adds an **AI building credits** panel for balance checks, redemption and admin code issuance.

## 3.0.6

### 修复

- 指定版本模组下载直接读取 ModDB API，兼容 Plugin SDK 3.0.0，修复扩展安装时的编译错误。

### Fixed

- Read release metadata directly from the ModDB API for specified-version downloads, keeping compatibility with Plugin SDK 3.0.0 and fixing extension installation build errors.

## 3.0.5

### 新增

- 在唯一绑定实例的群中发送 `模组ID@版本号`，从 ModDB 下载指定发布文件并上传到群文件。
- 向实例绑定群发送服务器启动与就绪通知。可选在服务端就绪后，按 `/modfileall` 的规则打包并发送该实例的全部模组。
- 新增的自动模组包推送选项默认为关闭，旧配置不会在升级后自动上传文件。

### Added

- Send `modid@version` in a group linked to exactly one instance to download the selected ModDB release and upload it to the group files.
- Notify linked groups when an instance starts and becomes ready. Optionally create and upload the full instance mod archive using the `/modfileall` rules after the server is ready.
- Automatic mod archive delivery defaults to off, so existing settings do not upload files after the extension update.
