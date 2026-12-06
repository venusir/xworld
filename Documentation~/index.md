# XWorld 文档

本目录是包内离线文档，随包分发。`Documentation~` 末尾的 `~` 让 Unity 不导入它，因此它不会出现在
Project 窗口或构建产物里。

## 内容

- 安装与依赖
- 目录与程序集
- 用法
- 已知限制

## 安装

在宿主工程的 `Packages/manifest.json` 中加入：

```json
"com.venusy609.xworld": "https://github.com/venusir/xworld.git"
```

或在 Package Manager 里用 **Add package from git URL** 填
`https://github.com/venusir/xworld.git`。

## 目录与程序集

| 程序集 | 目录 | 说明 |
|---|---|---|
| `Venusy609.XWorld` | `Runtime/` | 运行时 |
| `Venusy609.XWorld.Editor` | `Editor/` | 编辑器扩展，仅 Editor 平台 |
| `Venusy609.XWorld.Tests` | `Tests/Runtime/` | 运行时测试 |
| `Venusy609.XWorld.Editor.Tests` | `Tests/Editor/` | 编辑器测试 |

## 用法

（待补：公开 API 与使用示例。）

## 已知限制

（待补。）
