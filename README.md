# XWorld

XWorld 是 Unity 的插件包（UPM 包）。本仓的**包根即仓库根**，目录结构遵循 Unity 官方推荐的
[UPM 包布局](https://docs.unity3d.com/6000.4/Documentation/Manual/cus-layout.html)。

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

## 安装

在宿主工程的 `Packages/manifest.json` 中加入：

```json
"com.venusy609.xworld": "https://github.com/venusir/xworld.git"
```

或在 Package Manager 里用 **Add package from git URL** 填
`https://github.com/venusir/xworld.git`。

## 开发

本仓没有 `ProjectSettings/`，不是可直接用 Unity 打开的游戏工程。开发与调试的两种常见方式：

1. **宿主工程本地引用**：在宿主工程 `Packages/manifest.json` 写
   `"com.venusy609.xworld": "file:E:/UnityProjects/XWorld"`；
2. **嵌入包**：把本仓目录放到宿主工程的 `Packages/` 下（Unity 把 `Packages/<name>` 当作嵌入式包，
   直接编辑即可）。

两种方式下 Unity 都会生成 `Library/` 等目录，它们已被 `.gitignore` 排除。

## 测试

测试位于 `Tests/`，随包分发；宿主工程需在 `manifest.json` 的 `testables` 中启用本包后才能在
Unity Test Runner 里看到。运行时与编辑器各一个测试程序集，`optionalUnityReferences` 已包含
`TestAssemblies`。

## 约定

- 行尾由仓库根 `.gitattributes` 固定为 LF（`.bat` / `.cmd` 为 CRLF）；
- 所有资源与脚本的 `.meta` 一律入库；
- 程序集与命名空间统一使用 `Venusy609.` 前缀。

## 许可

MIT，见 `LICENSE.md`。
