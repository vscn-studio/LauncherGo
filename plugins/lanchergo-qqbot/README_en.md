# LauncherGo QQ Bot

[简体中文](README.md) | **English**

Install and enable the extension in **Extensions → Extension library**. Open **QQ Bot → Bot settings** and enter the URL and access token of your OneBot 11 forward WebSocket server. Under **Instance links**, select the game instance, enter the QQ group ID and the instance administrator's QQ number, then start the bot.

- In a linked group, send `/bind <player name>` and confirm the request in game. Linked players can use `/myinfo` in a private chat and `/tp` in the group. Configure destinations under **Teleport points**.
- Members can query server status and online players. Administrators can start and stop servers, send commands, manage passwords, export mod lists, and package and upload files to the group. Access depends on the group, administrator and instance links.
- Relay messages between QQ and game chat in both directions. Player joins, departures, deaths and server notifications each have their own switch. Custom commands can reply with text or images. **Command help** and the bot's `/help` show the same built-in commands.
- Under **Bot settings → ModDB news**, choose a linked QQ group and local publish time to enable daily posts. Admins can also use `/moddb` in a linked group to post the latest 10 mods. Enable AI and edit its prompt to filter mod types and write Chinese summaries. Each batch posts at most one mod per author. Posts use plain text, a cover image when available and a regular URL. Mods without a cover show `【无封面】` without an image.
- In a group linked to one instance, send `modid@version`, for example `survivalcomplements@1.0.0`, to download that ModDB release and upload its file to the group.
- Instance startup and ready notifications are sent to linked groups. Enable **Send all mods to linked groups after the instance starts** under **Bot settings → Connection** to create and upload the same full mod archive as `/modfileall` when the server is ready.

3.0.7 adds private `/aibuild <detail 1-10> <game version> <prompt>` blueprint generation. The bot sends a ZIP containing a `.vsbp` blueprint and a directly openable local HTML preview. The preview can load shapes and textures from the user's Vintage Story assets directory. QQ accounts receive 3 initial credits, spend 1 per request, and are refunded if generation or file delivery fails. The **AI building credits** extension-page action checks balances, redeems single-use codes and lets configured bot administrators issue codes. Generation uses the configured Chat Completions model and bundled vanilla catalogs for 1.22.0–1.22.7 and 1.23.0-pre.1–pre.3.

Since version 3.0.2, stopping a connection ends its active commands and closes the old WebSocket. Removing an instance closes its dedicated connection. On launcher versions that support restart recovery, the bot reuses the saved access token to restore previously running connections, including connections started manually.

## Use MCP with `/ai`

QQ Bot 3.0.1 and later support the MCP tools in LauncherGo 3.0.0 and later. Start **MCP server** in the launcher. Under **QQ Bot → Bot settings → AI**, enter a Chat Completions base URL, a model that supports tool calling, and its API key. Select **Allow admins to use /ai** and **Allow /ai to use LauncherGo MCP tools**.

- **Logs and mods.** Try `/ai Show the last five error logs for this instance` or `/ai List the disabled mods on this instance`. The bot can call several tools to answer one question.
- **Mod updates.** Version 3.0.3 can read a local mod inventory in pages and check ModDB for updates in parallel. Update the launcher as well to use both tools. Try `/ai List this server's installed mods and versions` or `/ai Check all installed mods for updates`. If one lookup fails, the other results remain available. If the model service stops responding, the bot returns the mod names and versions it has already retrieved.
- **What changed between launches.** With a launcher that records startup inventories, ask `/ai Compare the last two distinct startup inventories and summarize the authors' release notes for the versions that changed`. You can also compare the last launch with the current Mods directory. When an update spans several releases, the bot can read intermediate release notes if the authors published them on ModDB.
- **Server management.** Enable **Allow management operations** before starting the MCP server to let an administrator start or stop an instance, make backups or change settings. For example, send `/ai Back up the current save on the survival server`.

Dedicated connections, instance-bound groups and instance administrators can access their assigned instances. On a workspace-wide shared connection, a global administrator can use the full tool list in a private chat or a global group with no instance restriction. This includes launcher logs, instance creation and workspace-wide player management.

`src/Services/` contains the OneBot connection, command dispatch, event relay and SQLite player bindings. The bot stores settings and its default binding database in `extensions/data/qqbot/` under the current workspace. It also recognizes VS2QQ settings and existing databases from older workspaces.

[Extension manifest](manifest.json) · [MIT license](LICENSE) · [Component and protocol notices](NOTICE.md)
