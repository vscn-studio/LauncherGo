# Stratum 服务端适配

本文对照原版 Vintage Story 1.22.7 与 Stratum 1.22.7-stratum.3，依据上游提交 `c5ffd31` 的补丁、服务端源码及对应发行包。LauncherGo 支持 Windows x64 和 Linux x64。[源码](https://github.com/StratumServer/Stratum/tree/c5ffd31b6b520288a0a8993b427573ac740d1cba) · [发行版](https://github.com/StratumServer/Stratum/releases/tag/v1.22.7-stratum.3)

## 功能差异

| 范围 | 原版 | Stratum 的变化与 LauncherGo 管理入口 |
| --- | --- | --- |
| 安装和启动 | 解压原版程序，按服务端自己的 runtimeconfig.json 执行 VintagestoryServer.dll | StratumServer 是面向 .NET 10 的框架依赖单文件入口，按内嵌运行时配置启动。它校验并准备同版官方资源，将打过补丁的 API、服务端库及模组部署到自己的目录。使用独立构建目录、准备操作和显式实例数据路径。 |
| 配置和角色 | serverconfig.json 保存公共设置、角色与世界选项 | stratum.json 保存玩法、防护、隐私等设置，stratum-performance.json 保存优化策略，stratum-commands.json 保存命令与权限。serverroles.json 成为角色权威来源。复用公共设置页，专属页按文件分组编辑。 |
| 模拟和网络 | 原版实体、方块、事件监听、区块生成和发送调度 | 加入实体激活距离、区域并行、掉落物合并、寻路队列、分段地形生成、区块优先级、发送预算与背压、存盘平滑。按生成的配置提供布尔、数值和结构化参数编辑。效果随世界和模组组合变化。 |
| 游戏与运维 | 原版世界、存档、控制台、模组和玩家权限 | 新增家、传送申请、礼包、隐身、职业变更审批、分组友伤与合作战斗、公告、自动备份、登录保护、审核与反作弊。参数和访问规则适合可视化；需玩家身份、选中实体或手持物品的交互仍在游戏内执行。 |
| 命令 | 原版指令、日志与调试命令 | /stratum 提供 health、doctor、queues、chunks、entities、timings、preflight、reload 等子命令。pregen 按区块坐标执行区域预生成，可暂停、恢复、排队或停止。通过现有实例控制台发送，查看服务端回执。 |
| 性能和日志 | 原版日志和 LauncherGo Server Bridge 健康、采样报告 | 另有每秒一条 JSON 的 `stratum-metrics-<pid>` 本地命名管道，报告 Tick、在线玩家、队列、世界、网络、GC、线程和防护状态。仅在实例监控页面订阅。专属审计写入 Logs/stratum-audit.log。 |
| 兼容与替换 | 角色配置内嵌、原版运行调度与交互规则 | 当前 Stratum 声明 vanilla-compatible，通常允许原版客户端连接。原版角色保存路径、模拟调度和部分权限/隐私行为被修改。开启功能可改变 PvP、背包可见性、生成和实体行为。未从上述源码确认整组原版命令或存档格式被移除。二进制补丁可能改变依赖内部实现的模组行为。 |

维护参考包括引导入口、存储布局、角色迁移、命令注册和指标协议。[入口](https://github.com/StratumServer/Stratum/blob/c5ffd31/StratumServer/Program.cs) · [配置](https://github.com/StratumServer/Stratum/blob/c5ffd31/sources/VintagestoryLib/Vintagestory.Server/StratumRuntime.cs) · [角色](https://github.com/StratumServer/Stratum/blob/c5ffd31/patches/VintagestoryLib/Vintagestory.Server/ServerSystemLoadConfig.cs.patch) · [命令](https://github.com/StratumServer/Stratum/tree/c5ffd31/docs/commands) · [指标协议](https://github.com/StratumServer/Stratum/blob/c5ffd31/sources/VintagestoryLib/Vintagestory.Server/StratumMetricsPublisher.cs)

### 对原版行为的修改

- **世界更新。** 可分别调整模拟距离、区块生成与发送的预算、实体激活与碰撞、方块和事件监听器的更新频率、寻路、物品合并与清理、自动存盘和背包刷新。启用 `Shard` 后，实体与区块列的处理还受世界 X/Z 边界限制。这些设置会改变远处实体的更新频率、玩家进服时的加载速度和高负载时的排队行为。[性能配置与边界检查](https://github.com/StratumServer/Stratum/blob/c5ffd31/sources/VintagestoryLib/Vintagestory.Server/StratumConfig.cs)
- **玩家与权限。** 角色定义从公共配置拆到独立文件。聊天频道、角色前缀、背包可见性、客户端模组策略、方块交互检查、友军伤害及战斗期间退出规则都可以改变原版的默认行为。新实例还有 Stratum 自己的服务器名称、描述和欢迎语。[角色补丁](https://github.com/StratumServer/Stratum/blob/c5ffd31/patches/VintagestoryLib/Vintagestory.Server/ServerConfig.cs.patch) · [上游命令与玩法文档](https://github.com/StratumServer/Stratum/tree/c5ffd31/docs/commands)
- **独有的运维接口。** 原版也有日志、调试与性能工具。Stratum 增加了自己的命令访问规则、预检、区块预生成队列、计时采集、独立审计文件和按 PID 区分的本机指标管道。玩家侧的家、传送、礼包和职业申请可以在配置页设置权限或冷却时间，领取礼包、设置家和提交申请仍由玩家在游戏内完成。[运维命令](https://github.com/StratumServer/Stratum/blob/c5ffd31/sources/VintagestoryLib/Vintagestory.Server/CmdStratum.cs) · [预生成](https://github.com/StratumServer/Stratum/blob/c5ffd31/sources/VintagestoryLib/Vintagestory.Server/StratumPregenManager.cs)

## 安装与实例管理

1. 在 **版本 → Stratum** 表格按构建和发行通道选择下载，也可以使用工具栏导入当前平台的 ZIP 或本地目录。通知面板显示下载进度与安装结果。源码目录通过 `sources/VintagestoryLib/Vintagestory.Server/StratumInfo.cs` 识别构建，优先使用 `release-out` 中同构建的发行包，缺少时下载对应的 GitHub 标签。如果要使用本地源码改动，先按上游说明生成含补丁的发行包。
2. LauncherGo 探测发行程序的 `--stratum-version`，核对构建及基础版本。在线发行包校验 GitHub SHA-256。使用旧安装器的历史版本在表格中提供上游发行页入口。1.22.3 系列从 `1.22.3-stratum.16-indev.4` 起支持独立准备。准备阶段由 Stratum 读取官方版本清单，校验基础包并应用补丁。工作区 `servers` 中已有对应的官方压缩包时可以复用，首次准备仍需访问官方清单。完成后发布到 `<工作区>/servers/stratum/<构建>/`，版本表显示实际安装目录。[上游构建步骤](https://github.com/StratumServer/Stratum/blob/c5ffd31/docs/BUILDING.md)
3. 在 **实例 → 创建实例** 选择服务端类型与构建。导入已有实例时选择含 `serverconfig.json` 的数据目录。实例显示完整构建，如 `Stratum 1.22.7-stratum.3`，模组兼容检查沿用基础游戏版本 `1.22.7`。
4. 点击实例操作列中的 **实例设置** 可更改显示名称。要更改服务端，先安装目标构建并停止实例，再选择构建并应用。同类型实例可选择其他已安装版本，更改基础游戏版本前请备份世界。原版与 Stratum 互切时须选择相同基础游戏版本。实例 ID、数据路径、存档、模组及计划任务继续沿用。旧档案默认为原版。

切换到 Stratum 时，LauncherGo 将原版角色及默认角色写入 `serverroles.json`。切回原版时，从角色文件回填 `serverconfig.json`。已有文件在修改前备份到实例的 `ConfigBackups`。角色文件损坏、存在重复角色代码或找不到默认角色时，修复文件后可重试。Stratum 额外保存的命令、玩家和玩法数据留在实例目录，切回 Stratum 后可以继续使用。

## 实例配置

**实例配置 → Stratum 专属配置** 提供文件和功能组两个选择框，并共用底部的“取消、应用”。开关对应布尔值，数值使用步进输入框，列表和复杂对象支持 JSON。顶部显示当前文件的路径。导入和 JSON 编辑器均修改当前文件的草稿，点击“应用”后写盘；如果运行中的服务端已改写该文件，LauncherGo 提示重新载入。

| 文件 | 适合可视化管理的内容 |
| --- | --- |
| `serverconfig.json` | 两种服务端共用的端口、存档、世界规则、模组路径、连接与玩家上限 |
| `stratum.json` | 游戏规则、防护、隐私、分组、公告、备份、生物生成、登录保护、更新检查和匿名统计 |
| `stratum-performance.json` | 区块、网络、实体、预生成、计时采样和存盘预算。功能组直接位于文件根节点 |
| `stratum-commands.json` | 指令总开关、逐项权限、冷却、家的数量、传送申请、礼包和管理指令。功能组直接位于文件根节点 |
| `serverroles.json` | 默认角色、角色定义和权限列表。Stratum 实例的角色编辑集中在这里 |

`--genconfig` 会先生成公共配置和角色文件。首次运行前，专属页显示当前发行版的一组常用默认值，浏览页面不会生成文件。第一次启动后，重新打开或刷新配置页即可编辑服务端实际写出的全部分组。通用编辑器保留额外字段与原有键名，Stratum 自身会在启动或重载时重新序列化配置。可以通过运行管理发送 `/stratum reload` 重新载入玩法、性能与命令文件，角色及只在启动时读取的参数需要重启。

## 控制台、性能与日志

| 入口 | 操作与数据来源 |
| --- | --- |
| **实例操作 → Stratum 运行管理 → 实时指标** | 每秒读取当前游戏进程的命名管道，显示 TPS、目标 TPS、MSPT、CPU、工作集、托管内存、GC 暂停、线程、玩家、世界、区块队列、TCP/UDP 流量、防护及预检。流量单位按上游的字节数计算，为 KiB/s。停服或断线时清除旧读数，切换标签或关闭监控会释放管道。上游同一时刻只接收一个读者。 |
| **诊断与配置重载** | 发送健康检查、预检、区块、实体、寻路、队列及计时命令。支持开始/停止计时、查看报告和监听器。命令输出沿用实例控制台和实际服务器日志。 |
| **区块预生成** | 以区块坐标指定圆形半径或矩形两角，立即开始或加入队列。圆形可以使用世界中心。支持状态、暂停、继续、跳过、停止、查看和清空队列。允许范围、预算和是否启用由性能配置决定。 |
| **审计日志** | 打开现有日志浏览器并选中此实例的 `stratum-audit.log`。按上游 ISO 8601 UTC 时间拆分记录，支持筛选、搜索和加载更早记录。 |
| **服务器报告** | 原版与 Stratum 均可使用 Server Bridge 的历史时间线、热点、调用树和模组分析。报告可以在停服后查看。 |

## 适配实现

实例档案分别保存服务端类型、游戏基础版本、Stratum 构建和横幅偏好。版本安装器在临时目录中运行 `--stratum-prepare-only`，准备成功后发布；各实例由现有 ServerHost 调用平台原生的 `StratumServer`，传入 `--stratum-skip-bootstrap --dataPath <实例目录>`，并按实例偏好追加 `--stratum-no-banner`。手动启动、自动启动、崩溃重启及计划任务共用这条路径。引擎切换与启动采用同一个实例锁，切换时会重新检查进程状态。

专属配置使用现有表格、输入控件与 JSON 编辑器。诊断和预生成沿用已有控制通道。指标订阅独立于命令和 Server Bridge，只读取当前实例的游戏 PID。专属配置、运行管理及审计日志入口按服务端类型显示。

本次验证范围为 `1.22.7-stratum.3`。安装器检查发行程序是否支持独立准备与跳过引导的参数。自定义发行包应使用独立的构建号；同一工作区内，相同构建号会复用已准备的程序。修改角色定义请在停服后操作，运行中的 Stratum 会从内存保存角色文件。
