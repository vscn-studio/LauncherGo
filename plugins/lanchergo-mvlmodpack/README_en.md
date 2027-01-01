# MVL Modpack

Publish an MVL-compatible `modpack.json` for each server instance. Players can use the same link to import or update a pack.

1. Install and enable MVL Modpack in **Extensions → Extension library**, then open **MVL Modpack**.
2. Open the instance settings. Under **Publishing**, enter a listening port and a domain name or IP address that players can reach. The default port is `42422`. Use a separate port for each active instance. The default address `127.0.0.1` is for local testing.
3. Turn on publishing for the instance. Copy the manifest URL (e.g. `http://play.example.org:42422/modpack.json`) or the MVL import link and load it in MVL under **Add modpack → Import**.

Publishing is off by default. When enabled, the service listens on all interfaces on the selected TCP port and serves only `GET /modpack.json`. Turning off publishing or disabling the extension releases the port. The launcher restores each instance's settings when it starts the extension.

## Pack details

Open **Pack details** in the instance settings. These optional fields take effect when you save.

- **Name and ID** default to the instance name and its original generated ID. Use digits only (leading zeros are preserved), or start with an English letter and use only English letters and digits. Letters are converted to lowercase. MVL matches updates by ID and treats a new ID as a different pack.
- **Icon and website** accept HTTP and HTTPS URLs. MVL loads the icon from the direct image URL, which must be reachable by players.
- **Summary and description** appear in the import preview. MVL shows the multiline description when available and falls back to the summary.
- **Authors and tags** accept comma-separated lists.

## Mods and versions

The manifest uses the instance's game version and includes enabled universal and client mods with valid IDs and versions. A missing game version, an empty mod list or multiple enabled versions of one ID cause HTTP 503. Check the extension page or logs for details. MVL downloads each exact version from ModDB. Distribute private mods to players separately.

Requests read the current mod list with a five-second cache. Use Refresh to rescan immediately. The first publication and subsequent changes to pack details or mods use the server's local time in `yyyy.MMdd.HHmm` format, such as `2026.0102.0024`. A second change within a minute advances the version by one minute. Unchanged content keeps its version across requests and restarts.
