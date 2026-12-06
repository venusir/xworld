# XWorld

XWorld 是 Unity 的插件包（UPM 包）：一套**与具体游戏无关**的正交基础设施与编排原语。
本仓的**包根即仓库根**，目录结构遵循 Unity 官方推荐的
[UPM 包布局](https://docs.unity3d.com/6000.4/Documentation/Manual/cus-layout.html)。

- 包名：`com.venusy609.xworld`
- 最低 Unity 版本：`6000.3`（见 `package.json` 的 `unity` 字段）
- 文档：[`Documentation~/index.md`](Documentation~/index.md)（离线文档）· [`CHANGELOG.md`](CHANGELOG.md)（变更流水）

> 当前处于初始化阶段：包骨架、程序集与工程规范已就位，**尚未提供功能模块**。

## 该不该用

- **适合**：想要一个与架构解耦、按需引入的能力包，由你的工程决定实体模型、生命周期与时间模型。
- **不适合**：想要开箱即用的完整 GamePlay 框架——本包刻意不预设这类架构，不会替使用方决定玩法骨架。

## 安装

### 方式一：Git URL

在宿主工程的 `Packages/manifest.json` 中加入：

```json
"com.venusy609.xworld": "https://github.com/venusir/xworld.git"
```

或在 Package Manager 里用 **Add package from git URL** 填 `https://github.com/venusir/xworld.git`。
需要固定版本时钉 tag（形如 `#v0.1.0`）；发布后才存在 tag。

### 方式二：git 子模块 + `file:`

需要直接修改包代码时，把本仓作为子模块放进宿主工程，例如 `Submodules/XWorld/`，然后在
`Packages/manifest.json` 中写：

```json
"com.venusy609.xworld": "file:../Submodules/XWorld"
```

`file:` 路径相对 `Packages/manifest.json` 所在目录解析。

## 第三方依赖

`package.json` 的 `dependencies` **留空**：UPM 无法在清单里表达 Git URL 依赖，把版本钉在包清单里
只会让消费方无法覆盖。依赖版本的唯一真相是本表——消费方在自己的 `Packages/manifest.json` 里安装。

| 依赖 | 版本 | 用途 | 安装方式 |
|---|---|---|---|
| （当前无第三方依赖） | — | — | — |

装了本表以外的包才能编译时，说明表漏了：先补本表，再改代码。

## 模块索引

| 模块 | 目录 | 命名空间 | 说明 |
|---|---|---|---|
| （暂无模块） | — | — | — |

新增模块时同步本表；「主要功能」「可替换的实现」「可配置项」三张表在第一个模块落地时补上。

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

## 本仓开发

本仓没有 `ProjectSettings/`，不是可直接用 Unity 打开的游戏工程；编译与测试需要一个**宿主工程**
在 `manifest.json` 里以 `file:` 引用本仓并把本包加进 `testables`。

```powershell
# 包结构门禁：清单 / 程序集 / .meta / 行尾 / 链接 / 示例登记（无需 Unity）
pwsh -File Tools/check-package.ps1

# 编译与测试：需要一个已准备好上述前提的宿主工程
pwsh -File Tools/run-tests.ps1 -ProjectPath <Unity工程路径>
```

宿主工程建议放在本仓**同级**（例如 `XWorld.TestRun/`），**不要**建在本仓内——仓库根即包根，
Unity 工程文件会被当作包内容一起分发。工程规范、提交纪律与槽位见仓库根 `AGENTS.md`。

## 约定

- 行尾由仓库根 `.gitattributes` 固定为 LF（`.bat` / `.cmd` 为 CRLF），判据是 `git ls-files --eol`；
- 所有资源与脚本的 `.meta` 一律入库（`Documentation~/`、`Samples~/` 下除外）；
- 程序集与命名空间统一使用 `Venusy609.` 前缀；
- 编辑器菜单统一挂在 `Tools/XWorld/` 下。

## 许可

MIT，见 `LICENSE.md`。
