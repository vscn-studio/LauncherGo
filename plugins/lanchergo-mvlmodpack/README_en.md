# MVL Modpack

Publish an MVL-compatible `modpack.json` for each server instance. Players can use the same link to import or update a pack.

1. Install and enable MVL Modpack in **Extensions → Extension library**, then open **MVL Modpack**.
2. Open the instance settings. Enter a listening port and a domain name or IP address that players can reach. The default port is `42422`. Use a separate port for each active instance. The default address `127.0.0.1` is for local testing.
3. Turn on publishing for the instance. Copy the manifest URL (e.g. `http://play.example.org:42422/modpack.json`) or the MVL import link and load it in MVL under **Add modpack → Import**.

Publishing is off by default. When enabled, the service listens on all interfaces on the selected TCP port and serves only `GET /modpack.json`. Turning off publishing or disabling the extension releases the port. The launcher restores each instance's settings when it starts the extension.

The manifest uses the instance name and game version and includes enabled universal and client mods with valid IDs and versions. A missing game version, an empty mod list or multiple enabled versions of one ID cause HTTP 503. Check the extension page or logs for details. MVL downloads each exact version from ModDB. Distribute private mods to players separately.

Requests read the current mod list with a five-second cache. Use Refresh to rescan immediately. Each instance has a stable pack ID. The first publication and subsequent content changes use the server's local time in `yyyy.MMdd.HHmm` format, such as `2026.0102.0024`. A second change within a minute advances the version by one minute. Unchanged content keeps its version across requests and restarts.
