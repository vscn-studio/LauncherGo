# LauncherGo ServerMap 扩展

ServerMap 扩展把旧版 ServerMap 的独立网页入口迁移到扩展系统，页面和配置按实例管理。

## 已实现

- 实例选择、监听地址/端口、公开地址、自动启动和刷新间隔配置。
- 扩展内置 HTTP 服务，提供地图首页、/api/players、/api/status 和 /health。
- 从 LauncherGo 服务器进程读取在线玩家、坐标、维度、Ping 和服务器状态。
- 页面显示玩家位置列表，浏览器自动刷新，扩展页面提供运行状态和日志。

在「扩展 / 已安装」启用后打开 ServerMap 页面，选择实例并启动服务。默认监听 127.0.0.1:5081，可在右侧配置抽屉修改。

在“扩展 → 扩展库”导入本目录或 Git 仓库。根目录的 `manifest.json` 指向 `src/ServerMapExtension.csproj`（LauncherGo.PluginSdk 1.2.0）。`src/Services/MapService.cs` 实现 HTTP 接口，`src/Resources/index.html` 是嵌入 DLL 的地图网页，`src/Views/` 包含启动器页面和设置抽屉。

旧版依赖 ServerMap 模组生成区块瓦片、POI、传送和完整 WebCartographer 资源。本扩展先提供可运行的轻量地图服务和统一 API，复杂地图资源仍需要通过后续扩展接口接入，避免把大型游戏模组重新耦合到主程序。
