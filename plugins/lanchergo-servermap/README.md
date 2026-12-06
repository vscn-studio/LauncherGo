# LauncherGo 服务器地图扩展

**简体中文** | [English](README_en.md)

在“扩展 → 扩展库”安装本目录或 Git 仓库，启用后打开“服务器地图”。选择实例，部署内置地图模组并重启游戏服务器以加载它。在“地图设置”配置网页和游戏后端端口后启动地图，使用“打开地图”进入网页。

- 内置网页默认使用 2D 地图，提供瓦片、玩家、POI、轨迹和管理工具。扩展生成或保存模组配置时，缺省的 `Enable3D` 会写为 `false`。网页由独立进程提供，`/api` 请求通过本机回环地址转发给游戏内模组。可指定自定义网页目录、公开地址和 HTTPS 证书。
- 管理页显示模组版本、在线玩家、渲染进度和缓存重建状态。手动部署模组或重置网页前会检查目标，覆盖已有文件时保存备份。批量清空配置在“实例”标签。
- 每个实例的配置在其实例数据目录下的 `ServerMap/launchergo-map.json`，游戏模组连接设置在 `ModConfig/servermap.json`。网页工作进程、默认网页副本和心跳按实例隔离在 `extensions/data/servermap/runtime/`。

`src/Host/` 实现网页服务和代理，`src/Resources/` 提供网页、模组及其许可说明，`src/Services/` 管理进程、部署和备份。安装入口见 [manifest.json](manifest.json)。
