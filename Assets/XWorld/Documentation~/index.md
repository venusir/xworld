# XWorld 文档

本目录是包内离线文档，随包分发。`Documentation~` 末尾的 `~` 让 Unity 不导入它，因此它不会出现在
Project 窗口或构建产物里。

## 文档地图

| 文件 | 读者 | 内容 |
|---|---|---|
| 包根 `README.md` | 使用方 | 包定位、安装、依赖表、模块索引与 `testables` |
| 本文件 | 使用方 | 离线入口：目录与程序集、安装、用法与限制的索引 |
| [`UnityConventions.md`](UnityConventions.md) | 使用方与维护者 | Unity 插件 / UPM 包开发的可移植判据（自 XFramework 复制） |
| 包根 `CHANGELOG.md` | 使用方 | 每个用户可见变更的流水与迁移表 |
| 仓库根 `AGENTS.md` | 维护者 | 本仓工程规范（规则唯一真相）与项目槽位 |

## 安装

包在仓库的 `Assets/XWorld/` 子目录，安装地址要带 `?path=Assets/XWorld`。在宿主工程的
`Packages/manifest.json` 中加入：

```json
"com.venusy609.xworld": "https://github.com/venusir/xworld.git?path=Assets/XWorld"
```

或在 Package Manager 里用 **Add package from git URL** 填上面整条地址；
需要改包代码时改用 git 子模块 + `"file:../Submodules/XWorld/Assets/XWorld"`。详见包根 `README.md` 的「安装」。

## 目录与程序集

| 程序集 | 目录 | 说明 |
|---|---|---|
| `Venusy609.XWorld` | `Runtime/` | 运行时（单一 asmdef，模块以 `Runtime/<模块>/` 组织） |
| `Venusy609.XWorld.Editor` | `Editor/` | 编辑器扩展，仅 Editor 平台 |
| `Venusy609.XWorld.Tests` | `Tests/Runtime/` | 运行时测试（`testables` 启用后编译） |
| `Venusy609.XWorld.Editor.Tests` | `Tests/Editor/` | 编辑器测试（`testables` 启用后编译） |

## 用法

（待补：公开 API 与使用示例。第一个模块落地时同本目录新增模块页，并在包根 `README.md` 的
「模块索引」表登记。）

## 已知限制

- 当前包内**没有功能模块**，只有骨架、程序集与工程规范。
- 第三方依赖不在 `package.json` 里声明，必须由消费方 manifest 安装（见包根 `README.md` 依赖表）。
- `Samples~/Example` 目前只有说明文件，未在 `package.json` 的 `samples` 登记，因此不显示在
  Package Manager 的 Samples 页签。
