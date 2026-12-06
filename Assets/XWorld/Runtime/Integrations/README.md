# Integrations — 底座资产的适配器

每个底座资产一个**可选程序集**：默认不参与编译，装了资产、加了定义符号后才编译。
本包的中立面（`Venusy609.XWorld`）不引用这里；没有安装资产的工程引用本包时不会因为缺少资产而编译失败。

| 目录 | 资产 | 启用定义 | 状态 |
|---|---|---|---|
| `MapMagic/` | MapMagic 2（程序化地形） | `XWORLD_MAPMAGIC2` | 骨架 |
| `Digger/` | Digger Pro（地形挖洞 / 洞穴） | `XWORLD_DIGGER` | 骨架 |
| `MicroSplat/` | MicroSplat（地形着色） | `XWORLD_MICROSPLAT` | 骨架 |
| `Enviro/` | Enviro 3 – Sky and Weather | `XWORLD_ENVIRO3` | 骨架 |
| `AStar/` | A\* Pathfinding Project Pro | `XWORLD_ASTAR` | 骨架 |

## 启用方式

1. 在宿主工程安装资产（Asset Store）。
2. 找到资产自己的程序集名：资产目录下若有 `.asmdef`，用它的 `name`；没有 `.asmdef` 的资产（部分着色器
   或老包会把脚本放进 `Assembly-CSharp`）需要先在宿主工程里给它的脚本加一层程序集，否则本包无法引用。
3. 把程序集名填进对应目录的 `.asmdef` 的 `references`，并去掉 `defineConstraints`（或按需保留）。
4. 在 Player Settings → Scripting Define Symbols 里加对应定义。

## 为什么先只有骨架

适配器要读资产类型（`MapMagic.Terrains.TerrainTile`、`Digger.Modules.Core.DiggerSystem` 等），
库版本间的成员与命名并不稳定；在没有资产程序集的情况下写这些代码只能靠猜，编译不过就是白改。
因此这里先固定「一个资产一个程序集、默认不编译」的形状与契约，代码等宿主工程与资产版本确定后再写。
