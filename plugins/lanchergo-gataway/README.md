# LauncherGo TCP 网关扩展

Gateway 扩展迁移旧版 TCP Gateway 的核心转发能力，网关在 LauncherGo 进程内运行，配置和日志通过扩展界面管理。

## 已实现

- TCP 监听和客户端到后端的双向字节流转发。
- 后端名称、地址、端口、权重、实例关联和 Online / Draining / Disabled 状态。
- 后端 TCP 健康检查、连接超时、总连接数和单 IP 连接数限制。
- IP 黑名单、白名单、路由历史、连接统计和实时运行日志。
- 右侧配置抽屉，保存后可重启网关加载监听地址、后端和访问控制配置。

在「扩展 / 已安装」启用后打开 Gateway 页面，配置后端并启动。默认监听 0.0.0.0:42421，建议先配置明确的后端地址和防火墙规则。

在“扩展 → 扩展库”导入本目录或 Git 仓库。根目录的 `manifest.json` 指向 `src/GatewayExtension.csproj`（LauncherGo.PluginSdk 1.2.0）。`src/Services/` 实现转发、健康检查和访问控制，`src/Configuration/` 定义网关设置，`src/Views/` 包含运行状态和设置抽屉。

旧版 Gateway 的重定向模组、跨服迁移协议和独立 GatewayHost 进程依赖宿主内置服务。本扩展对外保持 TCP 网关核心行为，并保留 ProfileId 字段供后续重定向扩展使用。
