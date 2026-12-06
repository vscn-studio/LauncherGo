# LauncherGo ServerAuth 扩展

**简体中文** | [English](README_en.md)

在“扩展 → 扩展库”安装本目录或 Git 仓库，启用后打开“ServerAuth”。在实例行中部署或启用认证模组。首次加载模组需要重新启动游戏服务端。

- 在设置抽屉中修改登录超时、会话时长、Discourse 或 OAuth2/OIDC 配置。运行中的服务器会收到重载请求，扩展检查对应实例和请求的服务端回执。
- “玩家”支持按实例查看和搜索玩家、外部账号和 UID。打开详情可查看注册及登录记录。清除玩家密码和批量清空实例配置均需确认。

配置和玩家记录使用实例自己的 ModConfig 和模组数据。`src/Views/` 包含设置抽屉和玩家表，`src/Services/ServerAuthReload.cs` 负责关联重载回执。安装入口见 [manifest.json](manifest.json)。
