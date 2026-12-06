# XWorld 开发仓

本仓是 [XWorld](Assets/XWorld/README.md) 包的开发仓库：**仓库根是一个可被 Unity 直接打开的工程**，
包本体在 `Assets/XWorld/`。开发时用 Unity 打开本仓根目录即可编译、调试与跑测试；消费方按 subpath
安装这个包。

- 包名：`com.venusy609.xworld`
- 开发 / 验证 Unity 版本：`6000.4.5f1`（包要求的最低版本是 `6000.3`），基线渲染管线 **URP**
- 包文档：[`Assets/XWorld/README.md`](Assets/XWorld/README.md) · [`Assets/XWorld/Documentation~/index.md`](Assets/XWorld/Documentation~/index.md)

## 定位

XWorld 的目标是**搭建完整游戏世界的方案**，底座是五个商业资产：MapMagic 2（程序化地形）、Digger Pro
（地形挖洞）、MicroSplat（地形着色）、Enviro 3 – Sky and Weather（天空 / 光照 / 天气）、A\* Pathfinding Project Pro
（寻路图）。本包提供它们之间的编排层、数据契约与可复现的构建流程，**不重写资产能力**，也不含具体游戏内容。

五个资产是消费方自备的商业资产：不入本仓、不随包分发，版本要求见
[`Assets/XWorld/README.md`](Assets/XWorld/README.md) 的「底座资产」表。

## 用 Unity 打开

用 Unity Hub 的 **Add → Add project from disk** 选本仓根目录，或用命令行：

```powershell
& "D:\Program Files\Unity\6000.4.5f1\Editor\Unity.exe" -projectPath "E:\UnityProjects\XWorld"
```

`Assets/XWorld/` 会作为普通资源被导入，所以包代码直接参与编译；`Tests/` 下的程序集由本仓
`Packages/manifest.json` 的 `testables` 打开，在 Test Runner 里可见。`Samples~/`、`Documentation~/`
以 `~` 结尾，Unity 不导入，不会出现在 Project 窗口。

## 目录结构

| 路径 | 说明 | 是否随包分发 |
|---|---|---|
| `Assets/XWorld/` | UPM 包本体（`package.json` 在这里） | 是 |
| `Packages/manifest.json` | 本仓工程依赖与 `testables` | 否 |
| `ProjectSettings/` | 本仓工程设置（Force Text 序列化、LF 行尾） | 否 |
| `Tools/` | 维护脚本：结构门禁与 batchmode 测试 | 否 |
| `AGENTS.md` / `CLAUDE.md` | 维护者规则（`CLAUDE.md` 只是兼容入口） | 否 |

## 本仓开发命令

```powershell
# 结构门禁：清单 / 程序集 / .meta / 行尾 / 链接 / 示例登记（无需 Unity）
pwsh -File Tools/check-package.ps1

# 编译与测试：batchmode 打开本仓工程，跑 Unity Test Runner
pwsh -File Tools/run-tests.ps1 -ProjectPath .
```

工程规范、提交纪律、门禁判据与待填槽位见 [`AGENTS.md`](AGENTS.md)；包的使用方说明见
[`Assets/XWorld/README.md`](Assets/XWorld/README.md)。

## 许可

MIT，见 [`Assets/XWorld/LICENSE.md`](Assets/XWorld/LICENSE.md)。
