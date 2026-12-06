# Enviro — Enviro 3 – Sky and Weather

职责：天空、光照与天气的适配器。把资产的能力转成本包的契约（`IRebuildTarget` / `IWorldBuildStep`），
不在其中写编排逻辑。

状态：**骨架**，还没有代码。启用定义 `XWORLD_ENVIRO3`；启用前先把资产的程序集名填进
`Venusy609.XWorld.Integrations.Enviro.asmdef` 的 `references`，否则编译会报找不到类型。

启用后应实现：

- 把资产的重算入口包成 `IRebuildTarget`（声明 `Handles`，收到 `WorldRebuildRequest` 时只重算请求区域）；
- 资产产生的修改（例如挖洞）通过 `WorldRebuildScheduler.Invalidate` 通知其它适配器；
- 需要的初始化顺序写进 `IWorldBuildStep` 的 `DependsOn`，不要在适配器内部硬编码调用顺序。

已知限制：资产版本与程序集名未在本仓验证——宿主工程导入资产后，把实测的版本与程序集名补进这里。