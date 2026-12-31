# LauncherGo QQ Bot

[简体中文](README.md) | **English**

Install and enable the extension in **Extensions → Extension library**. Open **QQ Bot → Bot settings** and enter the URL and access token of your OneBot 11 forward WebSocket server. Under **Instance links**, select the game instance, enter the QQ group ID and the instance administrator's QQ number, then start the bot.

- When AI is enabled, members can mention the bot in a linked group to ask about public server settings and general game knowledge. Group AI has no MCP access and cannot query passwords, online player names or player data.
- Configure an OpenAI-compatible embeddings endpoint under **Bot settings → AI Embeddings** and enable background indexing to search mods by meaning in linked groups. For example, mention the bot and ask it to find mods about tea. Up to five matches appear in one message, with one line per mod containing its name, description, and link. The **AI Embeddings** page shows indexing progress. The SQLite index defaults to the bot data directory, with configurable batch size, catalog refresh interval, result count, and database path.
- Mention the bot with a ModDB alias link or a `/show/mod/<number>` link to receive a mod introduction in the same layout as ModDB news.
- Mention the bot and type `Wiki` followed by your question to search the Civilization Simulation Wiki. The [Wiki homepage](https://vscn-studio.github.io/Civilization-Simulation-Wiki/) and GitHub repository links search the whole site. Link an article or section to narrow the search. Answers include reference links. The bot downloads the Wiki from GitHub on first use and caches it in memory for 30 minutes. This works without AI Embeddings.

- In a linked group, send `/bind <player name>` and confirm the request in game. Linked players can use `/myinfo` in a private chat and `/tp` in the group. Configure destinations under **Teleport points**.
- Members can query server status and online players. Administrators can start and stop servers, send commands, manage passwords, export mod lists, and package and upload files to the group. Access depends on the group, administrator and instance links.
- Relay messages between QQ and game chat in both directions. Player joins, departures, deaths and server notifications each have their own switch. Custom commands can reply with text or images. **Command help** and the bot's `/help` show the same built-in commands.
- Under **Bot settings → ModDB news**, choose a linked QQ group and local publish time to enable daily posts. Daily posts and the admin command `/moddb` select up to five new and five updated mods. Enable interval posts independently, for example up to two mods every 60 minutes between 09:00 and 22:00 local time. Windows can cross midnight; equal start and end times allow all day. Automatic posts track delivered releases per group. Enable AI and edit its prompt to filter mod types and write Chinese summaries. Each batch posts at most one mod per author. Posts include a description, a cover image when available and a link. Mods without a cover show `【无封面】` without an image.
- In a group linked to one instance, send `modid@version`, for example `survivalcomplements@1.0.0`, to download that ModDB release and upload its file to the group.
- Instance startup and ready notifications are sent to linked groups. Enable **Send all mods to linked groups after the instance starts** under **Bot settings → Connection** to create and upload the same full mod archive as `/modfileall` when the server is ready.
- If NotRainMeow reports group file upload error `102902` or `302902` for a chunk (`cmdId=71`), the bot waits 10 seconds and checks the group's root folder. It retries the entire upload once only if the connection is unchanged and the listing shows no new file with the same name and size. Timeouts, disconnects and a bare `retcode=100` do not trigger a retry. Check the local bot log for details.

Since version 3.0.2, stopping a connection ends its active commands and closes the old WebSocket. Removing an instance closes its dedicated connection. On launcher versions that support restart recovery, the bot reuses the saved access token to restore previously running connections, including connections started manually.

## One bot for multiple groups and servers

When one QQ account uses several WebSocket connections, each connection ignores messages and commands from groups outside its own links. To avoid duplicate replies, assign each group to one connection. To link a group to multiple servers, add a row for each server on the same shared connection.

1. Select **Shared connection** in **QQ Bot** and configure OneBot once. Add the bot to each QQ group. Enable LauncherGo Server Bridge and chat events on each server.
2. Open **Bot settings → Instance links**. Enter one instance and one group ID per row. Repeat an ID to link the same group to multiple servers, or repeat an instance to link multiple groups. Enter the optional group name once per ID. A blank name defaults to the group ID.
3. Under **Connection**, enable **Relay QQ group chat to the server** and **Relay game chat**. By default, each row relays chat in both directions. Enable **Share chat across all linked groups and servers** under **Instance links** and save to share ordinary chat across the whole connection.

For example, link Survival and Creative to the Players group, then link Creative to the Builders group. By default both servers receive messages from Players. With sharing enabled, Builders also sees `[Players 20:15:03] Alex: Anyone online?` and both groups and Creative receive `[Survival 20:15:10] Sam: I'm here`.

Only rows linking a group to an instance participate. Global group IDs and administrator-only rows stay outside shared chat. Instances with saved dedicated connection settings use their own connection. Commands, player linking and server notifications retain their original scope.

## Message formatting

Under **Bot settings → Connection**, select **Enable native QQ Markdown** and save. This setting defaults to off for each connection. When enabled, group and private replies, ModDB posts and webhook notifications use OneBot `markdown` segments with `data.content`. Your OneBot service must support these segments. Rendering depends on the QQ client.

When disabled, the bot formats headings, lists and links as plain text. It retries a Markdown message once in plain text only when OneBot explicitly returns `failed`. Timeouts and disconnects do not trigger a retry. Game chat and privately delivered server passwords always use literal text. Images, group files and `/modslist md` exports are unchanged.

## Receive incoming webhooks

1. Under **Bot settings → Incoming webhook**, enable **Receive HTTP POST**, select a linked group from the dropdown, choose the listen IP and port, and set a shared secret. Save and start the bot. The default endpoint is `http://127.0.0.1:18765/webhook`. Use different ports for multiple connections on the same host.
2. In Discourse admin, create a webhook with a payload URL reachable from the forum server. Select JSON, enter the same secret and choose the events to deliver. Post notifications include the event name and the title, author, excerpt and link when available. A remote forum can reach the loopback endpoint through an HTTPS reverse proxy.
3. Other services can send `text/plain` or `application/json` with `Authorization: Bearer <secret>`, for example `{"text":"Server maintenance complete"}`. The body limit is 1 MiB. HTTP 204 confirms OneBot accepted the message, 401 indicates an invalid credential or signature, and 503 indicates delivery failed.

## Send lists and documents

Admins can send `/modslist md` or, with AI enabled, `/ai Send me the server mod list as a Markdown file with ModDB links`. Both read the full inventory from the linked instance without MCP. The export includes mod names, IDs, installed versions, sides, dependencies, enabled status and ModDB links. Local file and configuration paths are hidden by default. If ModDB lookup fails, the fallback URL uses the mod ID and may not resolve.

Mod lists requested through `/ai` support Markdown, TXT, CSV, Excel and PDF. Other AI replies can be sent as Markdown or TXT files. Try `/ai Write a beginner's guide and send it as a Markdown file`. Asking for Markdown formatting alone keeps the reply in chat.

Group requests upload to the current group's files. For private delivery, message the bot directly. OneBot needs access to the exported file and permission to upload group files. Attachments work with native QQ Markdown disabled.

## Use MCP with `/ai`

QQ Bot 3.0.1 and later support the MCP tools in LauncherGo 3.0.0 and later. Start **MCP server** in the launcher. Under **QQ Bot → Bot settings → AI**, enter a Chat Completions base URL, a model that supports tool calling, and its API key. Select **Allow admins to use /ai** and **Allow /ai to use LauncherGo MCP tools**.

- **Logs and mods.** Try `/ai Show the last five error logs for this instance` or `/ai List the disabled mods on this instance`. The bot can call several tools to answer one question.
- **Mod updates.** Version 3.0.3 can read a local mod inventory in pages and check ModDB for updates in parallel. Update the launcher as well to use both tools. Try `/ai List this server's installed mods and versions` or `/ai Check all installed mods for updates`. If one lookup fails, the other results remain available. If the model service stops responding, the bot returns the mod names and versions it has already retrieved.
- **What changed between launches.** With a launcher that records startup inventories, ask `/ai Compare the last two distinct startup inventories and summarize the authors' release notes for the versions that changed`. You can also compare the last launch with the current Mods directory. When an update spans several releases, the bot can read intermediate release notes if the authors published them on ModDB.
- **Mod update announcements.** In 3.0.18, try `/ai Compare mods on disk to the launch inventory at 2026-12-30 10:00 and write a plain text update announcement`. Time-based queries require LauncherGo 3.0.4 or later and default to UTC+8. For multiple accessible instances, prefix the question with `instance=ID`.
  The bot uses read-only MCP tools for the comparison and release notes, and looks up links and descriptions on ModDB. Check the launcher's MCP log for `list_mod_snapshots`, `compare_mod_snapshots` and `get_mod_changelog`. Changes on disk may still await a server restart.
- **Server management.** Enable **Allow management operations** before starting the MCP server to let an administrator start or stop an instance, make backups or change settings. For example, send `/ai Back up the current save on the survival server`.

Dedicated connections, instance-bound groups and instance administrators can access their assigned instances. On a workspace-wide shared connection, a global administrator can use the full tool list in a private chat or a global group with no instance restriction. This includes launcher logs, instance creation and workspace-wide player management.

`src/Services/` contains the OneBot connection, command dispatch, event relay and SQLite player bindings. The bot stores settings and its default binding database in `extensions/data/qqbot/` under the current workspace. It also recognizes VS2QQ settings and existing databases from older workspaces.

[Extension manifest](manifest.json) · [MIT license](LICENSE) · [Component and protocol notices](NOTICE.md)
