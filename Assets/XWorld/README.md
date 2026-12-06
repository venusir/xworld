# XWorld

XWorld 是 Unity 的 UPM 包：一套**以五个世界创建资产为底座**的编排层与数据契约。
本仓是一个 Unity 工程，包本体位于 `Assets/XWorld/`，目录结构遵循 Unity 官方推荐的
[UPM 包布局](https://docs.unity3d.com/6000.4/Documentation/Manual/cus-layout.html)。

底座的五个资产（消费方自备，见下文「底座资产」）：

| 资产 | 在本包里的角色 |
|---|---|
| MapMagic 2 | 程序化地形生成（高度、混合图、地块） |
| Digger Pro | 地形挖洞与洞穴编辑 |
| MicroSplat | 地形着色与材质分层 |
| Enviro 3 – Sky and Weather | 天空、光照、时间与天气 |
| A\* Pathfinding Project Pro | 寻路图生成与更新 |

本包**不重写**这五个资产的能力，只负责它们之间的编排：**构建顺序**（谁先谁后、依赖什么）、
**数据契约**（地形高度 / 洞 / 混合图 / 时间与天气各自以什么形式对外）、**失效与重建调度**
（上游变了，哪些下游必须重算）、以及把它们串成可复现的构建流程。

- 包名：`com.venusy609.xworld`
- 最低 Unity 版本：`6000.3`（见 `package.json` 的 `unity` 字段）；开发与验证基线的渲染管线是 **URP**
- 文档：[`Documentation~/index.md`](Documentation~/index.md)（离线文档）· [`CHANGELOG.md`](CHANGELOG.md)（变更流水）

> 当前处于初始化阶段：包骨架、程序集、工程规范与编排契约尚未落地，**尚无功能模块**。

## 该不该用

- **适合**：已经拥有（或打算购买）MapMagic 2、Digger Pro、MicroSplat、Enviro 3、A\* Pathfinding Project Pro，
  想把它们串成一条可复现的世界构建流程，而不是让每个资产各管一段、彼此不知道对方的状态。
- **不适合**：想要开箱即用的完整 GamePlay 框架，或想要替代上述任一资产的内置功能——本包不重写它们，
  也不替使用方决定实体模型、生命周期与玩法骨架。
- **注意**：五个底座资产是商业资产，**不随本包分发**。没有它们时，本包只有编排契约与不依赖资产的逻辑可用，
  涉及资产的适配器不会参与编译（见「底座资产」）。

## 安装

### 方式一：Git URL

包在仓库的 `Assets/XWorld/` 子目录，安装地址必须带子路径 `?path=Assets/XWorld`。
在宿主工程的 `Packages/manifest.json` 中加入：

```json
"com.venusy609.xworld": "https://github.com/venusir/xworld.git?path=Assets/XWorld"
```

或在 Package Manager 里用 **Add package from git URL** 填上面整条地址。
需要固定版本时在末尾钉 tag（形如 `...?path=Assets/XWorld#v0.1.0`）；发布后才存在 tag。

### 方式二：git 子模块 + `file:`

需要直接修改包代码时，把本仓作为子模块放进宿主工程，例如 `Submodules/XWorld/`，然后在
`Packages/manifest.json` 中写：

```json
"com.venusy609.xworld": "file:../Submodules/XWorld/Assets/XWorld"
```

`file:` 路径相对 `Packages/manifest.json` 所在目录解析。

## 底座资产

五个资产由消费方自行购买与导入到自己的工程，**其代码与许可证都不在本仓**。本包对它们的引用被隔离在
可选程序集里：装了什么资产就启用对应的适配器，没装的不会导致编译失败。

| 资产 | 用途 | 是否必需 | 版本 |
|---|---|---|---|
| [MapMagic 2](https://assetstore.unity.com/packages/tools/terrain/mapmagic-2-165157) | 程序化地形生成 | 是 | **待填**（随宿主工程导入后记录） |
| [Digger Pro](https://assetstore.unity.com/packages/tools/terrain/digger-pro-149753) | 地形挖洞 / 洞穴 | 是 | **待填** |
| [MicroSplat](https://assetstore.unity.com/packages/tools/terrain/microsplat-96478) | 地形着色（按模块） | 是 | **待填** |
| [Enviro 3 – Sky and Weather](https://assetstore.unity.com/packages/tools/particles-effects/enviro-3-sky-and-weather-271402) | 天空 / 光照 / 天气 | 是 | **待填** |
| [A\* Pathfinding Project Pro](https://assetstore.unity.com/packages/tools/behavior-ai/a-pathfinding-project-pro-87744) | 寻路图 | 是 | **待填** |

**「是否必需」的含义**：必需指核心编排（§「数据契约」里与地形、着色、天空、寻路相关的部分）以它们为前提；
缺任一资产时，与之相关的模块不可用，但包本身仍可编译。

## 第三方依赖

`package.json` 的 `dependencies` **留空**：UPM 无法在清单里表达 Git URL 依赖，把版本钉在包清单里
只会让消费方无法覆盖。依赖版本的唯一真相是本表——消费方在自己的 `Packages/manifest.json` 里安装。

| 依赖 | 版本 | 用途 | 安装方式 |
|---|---|---|---|
| （当前无 UPM 依赖） | — | — | — |

装了本表以外的包才能编译时，说明表漏了：先补本表，再改代码。

## 模块索引

| 模块 | 目录 | 命名空间 | 说明 |
|---|---|---|---|
| World | `Runtime/World/` | `Venusy609.XWorld.World` | 世界构建编排：步骤契约、依赖排序、构建报告 |
| Integrations | `Runtime/Integrations/` | `Venusy609.XWorld.Integrations.*` | 五个底座资产的可选适配器程序集（骨架，默认不编译） |

新增模块时同步本表；「主要功能」「可替换的实现」「可配置项」三张表在第一个模块落地时补上。

编排层的目标形态（**规划**）：跨资产失效信号（地形产出变了 → 洞 / 混合图 / 寻路图要重算）、
时间与天气到地形外观的单向同步、地块生命周期。构建管线已落地（`Runtime/World/`），其余契约先能在
没有底座资产的工程里定义和测试，装资产时只替换适配器。

## 测试

测试随包分发（`Tests/Runtime/`、`Tests/Editor/`），默认**不参与编译**。要在宿主工程的 Unity
Test Runner 里看到它们，需在 `Packages/manifest.json` 的 `testables` 中启用本包：

```json
"testables": [ "com.venusy609.xworld" ]
```

## 目录结构

| 路径 | 说明 |
|---|---|
| `package.json` | 包清单（`com.venusy609.xworld`） |
| `Runtime/` | 运行时程序集 `Venusy609.XWorld` |
| `Editor/` | 编辑器程序集 `Venusy609.XWorld.Editor`（引用 Runtime） |
| `Tests/Runtime/` | 运行时测试程序集 `Venusy609.XWorld.Tests` |
| `Tests/Editor/` | 编辑器测试程序集 `Venusy609.XWorld.Editor.Tests` |
| `Samples~/` | 示例（经 Package Manager 的 Samples 页签导入） |
| `Documentation~/` | 包内离线文档 |
| `README.md` / `CHANGELOG.md` / `LICENSE.md` / `Third Party Notices.md` | 包级文档与许可 |

`Samples~` / `Documentation~` 末尾的 `~` 让 Unity 不导入它们：前者经 Package Manager 的
Samples 页签导入，后者随包供离线阅读。

## 约定

- 行尾由仓库根 `.gitattributes` 固定为 LF（`.bat` / `.cmd` 为 CRLF），判据是 `git ls-files --eol`；
- 所有资源与脚本的 `.meta` 一律入库（`Documentation~/`、`Samples~/` 下除外）；
- 程序集与命名空间统一使用 `Venusy609.` 前缀；
- 编辑器菜单统一挂在 `Tools/XWorld/` 下。

## 许可

MIT，见 `LICENSE.md`。
