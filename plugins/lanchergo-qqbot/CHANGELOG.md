# QQ Bot extension changelog

## 3.0.18

### 服务器模组更新公告

- 管理员用 `/ai` 对比开服清单并生成模组更新公告时，机器人先通过 MCP 核实新增、更新和删除项。未开启 MCP 或无法完成对比时会提示原因。
- 公告使用 ModDB 返回的页面别名或资源 ID。机器人按实际升级范围读取作者日志，分批总结各版本内容，保留中间版本并标明缺失的资料。

### Server mod update announcements

- When an admin asks `/ai` for a mod update announcement comparing launch inventories, the bot uses MCP to verify additions, updates and removals first. It reports unavailable MCP access or failed comparisons.
- Links use the page alias or asset ID returned by ModDB. The bot reads author notes for the installed upgrade range, summarizes releases in batches and flags missing information.

## 3.0.17

### 多群和多服聊天

- 一个群的普通消息可以转发到多台绑定服务器。开启「所有绑定群和服务器互通聊天」后，同一连接下的绑定群和服务器还可以跨群、跨服聊天。默认关闭互通。
- 实例联动新增「群名」列。转发消息显示来源群名或实例名和本地时间，未填写群名时显示群号。

### Chat across groups and servers

- A group can send chat to multiple linked servers. Enable **Share chat across all linked groups and servers** to relay ordinary chat between groups and between servers on the same connection. Sharing defaults to off.
- Instance links now include an optional group name. Relayed messages show the source group or instance name and local time. Unnamed groups use their group ID.

## 3.0.16

### 文件发送与模组清单

- 管理员可用 `/ai` 将回答保存为 Markdown 或 TXT 附件。群内请求上传到当前群的群文件，私聊请求直接发给本人。
- 发送 `/ai 整理服务器模组清单，发给我 Markdown 文件` 可直接导出绑定实例的完整清单，无需开启 MCP。清单也支持 TXT、CSV、Excel 和 PDF。
- 启动器的 Markdown 导出新增可点击的 ModDB 链接，并修复无别名模组的详情页地址。请同步更新启动器以使用这两项改进。

### Attachments and mod lists

- Admins can request Markdown or TXT attachments through `/ai`. Group requests upload to the current group's files. Private requests go directly to the sender.
- Use `/ai Send me the server mod list as a Markdown file` to export the linked instance's full inventory without MCP. Mod lists also support TXT, CSV, Excel and PDF.
- Update the launcher as well for clickable ModDB links in Markdown exports and corrected page URLs for mods without aliases.

## 3.0.15

### ModDB 版本查询

- 群内 @机器人发送模组链接时，回复会单独显示 ModDB 最新发布记录中的版本号，避免把作者简介中的旧版本误报为最新版。
- 仅询问最新版本号时可直接返回查询结果。询问最新变更时，机器人会参考该版本的更新日志。

### ModDB version lookups

- Replies to mod links now show the version from the latest ModDB release in a separate field, so outdated descriptions no longer determine the reported version.
- The bot answers version-only questions directly and uses the latest release notes for questions about recent changes.

## 3.0.14

### 群聊问答

- 修复网页别名与模组标识不同或使用 `/show/mod/` 数字链接时，ModDB 查询失败或返回其他模组的问题。
- 新增 `@机器人 查 Wiki 问题`。支持全文检索文明模拟 Wiki，按文章或章节链接限定范围，并在回答中附上参考页。首次查询下载文档，缓存在内存中 30 分钟。

### Group questions

- Fixed failed or incorrect ModDB lookups for aliases that differ from mod identifiers and for numeric `/show/mod/` links.
- Mention the bot with `Wiki` and a question to search the Civilization Simulation Wiki. Article and section links narrow the search. Answers include reference links. The bot downloads the documents on first use and caches them in memory for 30 minutes.

## 3.0.13

### 消息格式

- 「机器人设置 → 连接」新增「启用 QQ 原生 Markdown」，默认关闭。群聊和私聊回复、ModDB 推送及 Webhook 通知可使用原生标题、加粗和链接。OneBot 明确拒绝时自动改用纯文本重试一次。
- 整理 AI 回答、模组简介和论坛摘要中的 Markdown 标记，纯文本模式保留可读的分行和完整链接。

### Message formatting

- **Bot settings → Connection** now offers native QQ Markdown for group and private replies, ModDB posts and webhook notifications. It defaults to off. The bot retries once in plain text if OneBot explicitly rejects the message.
- Plain-text replies remove Markdown formatting from AI answers, mod descriptions and forum excerpts while keeping line breaks and URLs.

## 3.0.12

### 修复

- 修复无自定义别名的模组推送链接错误，改用模组库详情页所需的 Asset ID。

### Fixed

- Fix mod post links for mods without a custom alias by using the asset ID required by ModDB detail pages.

## 3.0.11

### 调整

- 语义搜索结果合并为一条纯文本消息，每个模组一行，显示名称、简介和链接。
- 搜索结果数量配置调整为每条消息最多 5 个。

### Changed

- Combine semantic search results into one plain-text message with one line per mod, containing its name, description, and link.
- Limit semantic search results to five mods per message.

## 3.0.10

### 新增

- 新增 AI Embeddings 模组语义搜索，可在绑定群内 @机器人按自然语言查找 ModDB 模组，并复用模组推送卡片排版。
- 新增独立的嵌入模型、API、索引批次、目录同步、搜索结果和 SQLite 数据配置，并显示索引进度。

### Added

- Add AI Embeddings semantic search for ModDB mods in linked groups. Mention the bot with a natural-language request to find mods. Results reuse the ModDB post layout.
- Add embeddings API and model settings, indexing batch size, catalog refresh interval, result count, SQLite storage configuration, and indexing progress.

## 3.0.9

### 新增

- 在已绑定群内 @机器人提问，可咨询服务器公开配置和基础游戏知识。群聊 AI 不连接 MCP，禁止查询或披露密码、玩家数据等隐私，并以无 Markdown、无空行的纯文本回复。
- 在群内发送 ModDB 模组链接并 @机器人，可获取与推送一致的模组介绍卡片。支持文明模拟 Wiki 的 GitHub 仓库和 GitHub Pages 链接问答。

### Added

- Answer questions about public server settings and general game knowledge when the bot is mentioned in a linked group. Group AI has no MCP access, rejects requests for passwords and player data, and formats answers as compact plain text.
- Describe linked ModDB mods using the existing news card format and answer questions from the Civilization Simulation Wiki GitHub repository or Pages site.

## 3.0.8

### 调整

- QQ Bot 可接收 Discourse 签名网络钩子和带 Bearer 密钥的通用 POST，并将通知以纯文本发送到配置的 QQ 群。每个连接可在「入站 Webhook」中设置监听地址、端口、目标群和密钥。
- ModDB 每日推送和手动指令 `/moddb` 从最新发布、最新更新各选最多 5 个模组。新增间隔推送，可设置分钟数、每次数量和允许发送的本机时段，支持跨午夜。
- 移除 QQ Bot 的 AI 建筑生成、积分和兑换码管理。
- 群文件上传回执超时时核对群文件记录，避免将已送达的模组包报告为发送失败。

### Changed

- QQ Bot can receive signed Discourse webhooks and generic POST requests with Bearer authentication. Configure the listen address, port, secret and destination QQ group under **Incoming webhook** to forward notifications as plain text.
- Daily ModDB posts and the manual `/moddb` command select up to five newly published and five recently updated mods. Interval posts have a configurable frequency, batch size and local sending window, including overnight windows.
- Remove AI blueprint generation, credits, and redemption codes from QQ Bot.
- Check group files when an upload acknowledgement times out to avoid reporting delivered mod archives as failed.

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
