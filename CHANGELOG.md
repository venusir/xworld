# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/en/1.0.0/)
and this project adheres to [Semantic Versioning](http://semver.org/spec/v2.0.0.html).
版本号的唯一来源是 `package.json` 的 `version`；本文件顶部小节与之一致。

破坏性变更先写进下面的「迁移」表，再在对应版本小节里列条目。

## 迁移

| 旧 | 新 | 说明 |
|---|---|---|
| （当前无破坏性变更） | — | — |

## [0.1.0] - 2026-12-06

### Added

- 初始化包骨架：`package.json`、`README.md`、`CHANGELOG.md`、`LICENSE.md`、
  `Third Party Notices.md`，以及 `Runtime/`、`Editor/`、`Tests/`、`Samples~/`、
  `Documentation~/` 五个目录与对应程序集定义（`Venusy609.XWorld`、
  `Venusy609.XWorld.Editor`、`Venusy609.XWorld.Tests`、`Venusy609.XWorld.Editor.Tests`）。
- 工程规范：`AGENTS.md`（维护者规则唯一真相）与 `CLAUDE.md`（兼容指针）；
  `Documentation~/UnityConventions.md`（自 XFramework 复制的 Unity 插件开发模板，已按本仓
  「仓库根即包根」的形态适配）。
- 结构门禁 `Tools/check-package.ps1`：校验 `package.json` 字段、asmdef 引用、`.meta` 完备性、
  已跟踪文件行尾、包内相对链接与 `Samples~` 登记。
- 测试入口 `Tools/run-tests.ps1`：对宿主工程以 Unity batchmode 运行包内测试（尚无宿主工程，
  未实测）。
- `README.md` 重构为使用方入口：两种安装方式、第三方依赖表、模块索引、`testables` 前提与
  开发本仓的三条命令。
