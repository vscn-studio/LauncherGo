# LauncherGo TCP Gateway

[简体中文](README.md) | **English**

Import this folder or its Git repository from **Extensions → Extension library**. Enable the extension and open **TCP Gateway**. By default, the gateway listens on `0.0.0.0:42421` and routes connections to its first backend at `127.0.0.1:42420`.

- Open **Backends** to add a server address, set its routing weight and link it to a game instance. Each backend has a stable server ID. The gateway supports TCP health checks, total and per-IP connection limits, and allowlists or blocklists for IP addresses and CIDR ranges.
- Saving settings applies backend and access-rule changes while the gateway is running. After changing the listening address or port, stop and start the gateway to apply the change.
- Use **Deploy redirect mod** on the linked instances to transfer a player or drain all players to another backend. Maintenance mode keeps existing connections open and stops routing new players to that backend. **Backend metrics** and **Routing history** show traffic, connection failures and transfers.

The extension stores its settings and routing history in `extensions/data/gateway/` under the current workspace. In the source tree, `src/Host/` contains the standalone gateway process, `src/Services/` manages the process, configuration and mod deployment, and `src/Views/` contains the management pages.

[Extension manifest](manifest.json) · [MIT license](LICENSE) · [Redirect mod license](src/Resources/launchergoredirect/LICENSE.txt)
