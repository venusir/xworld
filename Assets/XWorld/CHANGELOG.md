# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).
版本号的唯一来源是 `package.json` 的 `version`；本文件顶部小节与之一致。

破坏性变更先写进下面的「迁移」表，再在对应版本小节里列条目。

## 迁移

| 旧 | 新 | 说明 |
|---|---|---|
| `https://github.com/venusir/xworld.git` | `https://github.com/venusir/xworld.git?path=Assets/XWorld` | 0.2.0 起包体位于仓库的 `Assets/XWorld/`；仓库根改为可直接用 Unity 打开的工程。子模块方式的 `file:` 路径同样要指到 `Assets/XWorld` |

## [Unreleased]

### Added

- 新增 `World` 模块（`Runtime/World/`）：世界构建编排的步骤契约 `IWorldBuildStep`、共享上下文
  `WorldBuildContext`、执行报告 `WorldBuildReport` 与按依赖排序的 `WorldBuildPipeline`。根因：五个底座资产
  各自都有「什么时候该重算」的入口，但彼此不知道对方的产出，构建顺序只能靠人记；先把顺序与契约固化成
  可测试的代码，适配器才有落点。排序在每次执行时计算，同层保持注册顺序，依赖缺失 / 重复 / 成环在动手前
  就报错。
- 新增 `WorldRebuildScheduler`：跨资产失效的信号合并与分发。`WorldInvalidation` 区分地形高度 / 洞 /
  地表外观 / 寻路图，`WorldRegion` 承载影响区域，`IRebuildTarget` 声明自己关心哪类产物。同一目标同一
  类别的多次失效在 flush 前合并为一次（区域取并集），目标之间互不阻塞，重建中再次失效顺延到下一轮。
  根因：挖洞后「地表图 + 寻路图」都该更新，逐个立刻重算是 N 倍开销，且目标互相触发会成环。
- 新增 `Runtime/Integrations/`：五个底座资产各一个**可选适配器程序集**（`Venusy609.XWorld.Integrations.MapMagic`
  / `.Digger` / `.MicroSplat` / `.Enviro` / `.AStar`），`autoReferenced: false` 且由 `XWORLD_*` 定义符号
  控制编译，默认不参与编译。根因：五个资产是消费方自备的商业资产，若中立面直接引用它们，没装资产的工程
  引用本包就会编译失败；先固定「一个资产一个程序集」的形状，代码等宿主工程与资产版本确定后再写。
  各目录 README 记录了启用步骤与「资产没有 asmdef 时需先包一层程序集」的前提。

### Changed

- **项目定位**：从「与具体游戏无关的正交基础设施与编排原语」改为「以 MapMagic 2、Digger Pro、MicroSplat、
  Enviro 3、A\* Pathfinding Project Pro 为底座的世界创建方案」。根因：这五个资产已覆盖地形生成、挖洞、着色、
  天空与寻路这些世界创建的重活，本包若再提供一层通用原语，既与它们重叠，也无法解决它们彼此不知道对方状态的
  问题——真正的缺口是跨资产的依赖与失效重建。公共 API 因此以「编排契约」为主，而不是「基础设施原语」。
  相应改写 `README.md`（新增「底座资产」表与规划说明）、仓库根 `README.md`（新增「定位」）、
  `AGENTS.md`（§1 定位、§3 适配器为可选程序集、§12 槽位）。
- 渲染管线基线定为 **URP**，开发版本 `6000.4.5f1`。根因：MicroSplat 与 Enviro 3 的适配按管线绑定，
  必须先钉一条基线，否则适配器无法收敛。

## [0.2.0] - 2026-12-06

### Changed

- **包体位置**：从仓库根移到 `Assets/XWorld/`，仓库根改为 Unity 工程（含 `ProjectSettings/`、
  `Packages/manifest.json`、`Assets/`）。根因：只能在 Unity 里打开一个工程才有编译与测试反馈，
  原先「仓库根即包根」的布局必须靠外部宿主工程才能验证包代码。代价是消费方安装地址要带
  `?path=Assets/XWorld`（见迁移表）；收益是本仓自身即可编译、调试与跑测试。
- `README.md` 拆成两份：包根 `README.md` 面向使用方（安装 / 依赖 / 模块索引 / 测试），
  仓库根 `README.md` 面向维护者（用 Unity 打开、目录结构、开发命令）。
- `Documentation~/index.md` 的安装地址与文档地图同步新布局；`Documentation~/UnityConventions.md`
  撤回按旧布局加的适配，恢复模板原文（模板本就假设包在 `Assets/<包名>/`）。
- `Tools/check-package.ps1` 默认扫描 `Assets/XWorld` 包根，并额外校验仓库根工程文件；
  `Tools/run-tests.ps1` 默认以本仓为宿主工程，外部宿主工程改为显式传 `-ProjectPath`。

### Added

- 骨架冒烟测试 `Tests/Editor/PackageBootstrapTests.cs`：断言运行时程序集已加载，让「测试通道
  是否接通」可判定——没有测试时无法区分「已接通」与「测试程序集被静默跳过」。

## [0.1.0] - 2026-12-06

### Added

- 初始化包骨架：`package.json`、`README.md`、`CHANGELOG.md`、`LICENSE.md`、
  `Third Party Notices.md`，以及 `Runtime/`、`Editor/`、`Tests/`、`Samples~/`、
  `Documentation~/` 五个目录与对应程序集定义（`Venusy609.XWorld`、
  `Venusy609.XWorld.Editor`、`Venusy609.XWorld.Tests`、`Venusy609.XWorld.Editor.Tests`）。
- 工程规范：`AGENTS.md`（维护者规则唯一真相）与 `CLAUDE.md`（兼容指针）；
  `Documentation~/UnityConventions.md`（自 XFramework 复制的 Unity 插件开发模板）。
- 结构门禁 `Tools/check-package.ps1`：校验 `package.json` 字段、asmdef 引用、`.meta` 完备性、
  已跟踪文件行尾、包内相对链接与 `Samples~` 登记。
- 测试入口 `Tools/run-tests.ps1`：以 Unity batchmode 运行包内测试。
- `README.md` 重构为使用方入口：两种安装方式、第三方依赖表、模块索引、`testables` 前提。
