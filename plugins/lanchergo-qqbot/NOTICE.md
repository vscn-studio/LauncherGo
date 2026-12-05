# QQ Bot 组件与协议

QQ Bot 扩展代码版权所有 © 2026 HansJack，采用 MIT 许可证。机器人通过 OneBot 11 正向 WebSocket 协议与用户配置的实现通信。[扩展许可证](LICENSE) · [OneBot 11 规范](https://github.com/botuniverse/onebot-11)

玩家绑定数据使用 Microsoft.Data.Sqlite 11.0.0（Microsoft，MIT）、SQLitePCLRaw 3.0.5（SourceGear，Apache-2.0）和 SQLite 3.53.4（公有领域）。这些依赖由 NuGet 还原。启动器在 `THIRD-PARTY-LICENSES/` 中分发组件清单与许可原文。[Microsoft.Data.Sqlite 源码](https://github.com/dotnet/efcore) · [SQLitePCLRaw 源码](https://github.com/ericsink/SQLitePCL.raw) · [SQLite 许可](https://sqlite.org/copyright.html)

AI 工具调用使用 ModelContextProtocol.Core 1.4.2 和 Microsoft.Extensions.AI.Abstractions。MCP SDK 随附 Apache-2.0 许可与早期 MIT 代码的声明，Microsoft 扩展库采用 MIT 许可。[MCP SDK 许可](https://github.com/modelcontextprotocol/csharp-sdk/blob/v1.4.2/LICENSE) · [Microsoft 扩展库](https://github.com/dotnet/extensions)

游戏事件和玩家绑定调用启动器的 Server Bridge 服务。桥接模组中的 LithosProbe 由 imtsubaki（tsu）提供，桥接模组随附其 MIT 许可证和诊断依赖声明。[Server Bridge 署名](https://github.com/vscn-studio/LauncherGo/tree/3.0.0/LauncherGo.Services/EmbeddedMods/serverbridge)
