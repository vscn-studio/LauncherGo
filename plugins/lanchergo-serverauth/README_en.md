# LauncherGo ServerAuth

[简体中文](README.md) | **English**

Install this folder or its Git repository from **Extensions → Extension library**. Enable the extension and open **ServerAuth**. In the row for your instance, select **Deploy and enable authentication mod**, then restart the game server to load the mod for the first time.

The launcher ships the authentication mod separately from the extension. After manual deployment, the installed mod version appears below the instance table. To upgrade the mod, update and restart the launcher, deploy the mod and restart the game server.

ServerAuth 3.0.4 and later can be installed with the older SDK. If the launcher lacks account unlinking support, the **Players** tab shows an upgrade notice. Update to LauncherGo 3.0.5-pre.3 or later and restart to enable the unlink button without reinstalling the extension.

- Open the instance settings to change the login timeout, remembered session duration, Discourse settings or OAuth2/OIDC settings. When the server is running, the extension requests a configuration reload. Starting with 3.0.5, it checks both console output and the instance's `Logs/server-main.log`. If confirmation times out, search the log for the request ID shown in the message to find the `[SERVER-AUTH] reload` result or error.
- Under **Players**, select an instance and search by player name, external account or UID. Open a player's details to see their registration and login history. Clearing a player's password, unlinking external accounts, or clearing authentication settings for selected instances requires confirmation. Unlinking also clears remembered sessions.
- For external sign-in, the client copies the link, opens the browser and shows instructions in chat. OAuth2/OIDC takes priority if both providers are enabled. With neither enabled, use `/register` or `/login` in chat. The game's own account verification remains independent.
- Administrators can use `/serverauth admin unbind <player> [discourse|oauth2|all]` to unlink external accounts. Omitting the provider unlinks all external accounts.
- Login timeout and remembered-session duration now use the full integer configuration range without the former 10-minute and 24-hour caps.

Each instance keeps its own settings in `ModConfig` and its player records in the mod's data. In the source tree, `src/Views/` contains the settings panel and player table. `src/Services/ServerAuthReload.cs` matches reload requests to server replies.

[Extension manifest](manifest.json) · [MIT license](LICENSE)
