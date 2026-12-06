# LauncherGo ServerAuth

[简体中文](README.md) | **English**

Install this folder or its Git repository from **Extensions → Extension library**. Enable the extension and open **ServerAuth**. In the row for your instance, select **Deploy and enable authentication mod**, then restart the game server to load the mod for the first time.

- Open the instance settings to change the login timeout, remembered session duration, Discourse settings or OAuth2/OIDC settings. When the server is running, the extension requests a configuration reload and checks that the reply matches both the instance and the request ID.
- Under **Players**, select an instance and search by player name, external account or UID. Open a player's details to see their registration and login history. Clearing a player's password or clearing authentication settings for selected instances requires confirmation.

Each instance keeps its own settings in `ModConfig` and its player records in the mod's data. In the source tree, `src/Views/` contains the settings panel and player table. `src/Services/ServerAuthReload.cs` matches reload requests to server replies.

[Extension manifest](manifest.json) · [MIT license](LICENSE)
