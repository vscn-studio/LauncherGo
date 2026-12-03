# ServerAuth 扩展

此扩展把旧版 ServerAuth 页面迁移到 LauncherGo 扩展系统，支持实例级 ServerAuth 配置、Discourse、OAuth2/OIDC、认证模组部署与启停、玩家列表和清除密码。

在“扩展 → 扩展库”选择含 `manifest.json` 的本目录，或安装根目录包含该清单的 Git 仓库。

开发时打开 `src/ServerAuthExtension.csproj`（LauncherGo.PluginSdk 1.2.0）。`ServerAuthExtension.cs` 注册页面，`src/Views/` 包含认证页面、玩家表格和设置抽屉。认证数据通过宿主的 `Authentication` 接口按实例读写。
