# LauncherGo ServerAuth

[简体中文](README.md) | **English**

Install this folder or its Git repository from **Extensions → Extension library**. Enable the extension and open **ServerAuth**. In the row for your instance, select **Deploy and enable authentication mod**, then restart the game server to load the mod for the first time.

- Open the instance settings to change the login timeout, remembered session duration, Discourse settings or OAuth2/OIDC settings. When the server is running, the extension requests a configuration reload and checks that the reply matches both the instance and the request ID.
- Under **Players**, select an instance and search by player name, external account or UID. Open a player's details to see their registration and login history. Clearing a player's password, unlinking external accounts, or clearing authentication settings for selected instances requires confirmation. Unlinking also clears remembered sessions.
- On first entry, players can choose game-account authentication or an enabled Discourse or OAuth2/OIDC provider in a native in-game window. Discourse authentication also supports offline players.
- Administrators can use `/serverauth admin unbind <player> [discourse|oauth2|all]` to unlink external accounts. Omitting the provider unlinks all external accounts.
- Login timeout and remembered-session duration now use the full integer configuration range without the former 10-minute and 24-hour caps.

Each instance keeps its own settings in `ModConfig` and its player records in the mod's data. In the source tree, `src/Views/` contains the settings panel and player table. `src/Services/ServerAuthReload.cs` matches reload requests to server replies.

[Extension manifest](manifest.json) · [MIT license](LICENSE)
