# QQ Bot extension changelog

## 3.0.6

### 修复

- 指定版本模组下载直接读取 ModDB API，兼容 Plugin SDK 3.0.0，修复扩展安装时的编译错误。

### Fixed

- Read release metadata directly from the ModDB API for specified-version downloads, keeping compatibility with Plugin SDK 3.0.0 and fixing extension installation build errors.

## 3.0.5

### 新增

- 在唯一绑定实例的群中发送 `模组ID@版本号`，从 ModDB 下载指定发布文件并上传到群文件。
- 向实例绑定群发送服务器启动与就绪通知。可选在服务端就绪后，按 `/modfileall` 的规则打包并发送该实例的全部模组。
- 新增的自动模组包推送选项默认为关闭，旧配置不会在升级后自动上传文件。

### Added

- Send `modid@version` in a group linked to exactly one instance to download the selected ModDB release and upload it to the group files.
- Notify linked groups when an instance starts and becomes ready. Optionally create and upload the full instance mod archive using the `/modfileall` rules after the server is ready.
- Automatic mod archive delivery defaults to off, so existing settings do not upload files after the extension update.
