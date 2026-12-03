# ServerBridge 扩展

此扩展把旧版 ServerBridge 管理功能迁移到扩展系统，支持实例级桥接配置、模组部署和启停、令牌轮换、服务器查询、控制台指令以及事件订阅日志。

在“扩展 → 扩展库”导入本目录或 Git 仓库，根目录的 `manifest.json` 指向 `src/ServerBridgeExtension.csproj`（LauncherGo.PluginSdk 1.2.0）。

`src/Views/` 包含查询、命令、事件和设置界面。`src/Services/BridgeSubscriptions.cs` 管理每个实例的事件订阅，并在停用扩展时释放。
