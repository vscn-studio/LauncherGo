# LauncherGo Server Map

[简体中文](README.md) | **English**

Install this folder or its Git repository from **Extensions → Extension library**. Enable the extension and open **Server Map**. Select an instance, deploy the bundled map mod and restart the game server to load it. In **Map settings**, choose separate ports for the web host and the game backend. Start the map and select **Open map** to view it in your browser.

- The bundled site opens in 2D and shows map tiles, players, points of interest and trails. It also includes map administration tools. When the extension creates or saves the mod configuration, it sets a missing `Enable3D` value to `false`. A separate process serves the website and forwards `/api` requests over the loopback interface to the in-game mod. You can configure a custom web directory, public URL and HTTPS certificate.
- The management page shows the installed mod version, online players, rendering progress and cache rebuild status. Before manually deploying the mod or resetting the web files, the extension checks the destination and backs up files it will replace. To clear settings for several instances, select them on the **Instance** tab.
- Each instance stores its map settings in `ServerMap/launchergo-map.json` and its mod connection settings in `ModConfig/servermap.json`, relative to the instance data directory. The web process has a separate runtime directory for each instance under `extensions/data/servermap/runtime/`, with its copy of the bundled site and its heartbeat file.

In the source tree, `src/Host/` contains the web server and API proxy. `src/Resources/` contains the site, game mod and their notices. `src/Services/` manages processes, deployments and backups.

[Extension manifest](manifest.json) · [MIT license](LICENSE) · [Third-party notices for the site and mod](THIRD-PARTY-NOTICES.md)
