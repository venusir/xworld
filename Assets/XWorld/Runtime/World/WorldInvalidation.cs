using System;

namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 世界产物失效的种类（位标志）：一次挖掘可能同时让洞、地表混合图与寻路图失效。
    /// 每种失效对应一个可能重算的产物，由 <see cref="IRebuildTarget.Handles"/> 声明谁负责。
    /// </summary>
    [Flags]
    public enum WorldInvalidation
    {
        /// <summary>无失效。</summary>
        None = 0,

        /// <summary>地形高度被修改（生成、抬升、塌陷）。</summary>
        TerrainHeight = 1,

        /// <summary>地形上开了洞 / 加了洞穴（Digger Pro 一类的布尔修改）。</summary>
        TerrainHoles = 2,

        /// <summary>地表外观需要重算（MicroSplat 混合图、纹理权重）。</summary>
        SurfaceAppearance = 4,

        /// <summary>寻路图需要更新（A\* 的节点与连接）。</summary>
        NavigationGraph = 8,

        /// <summary>以上全部。</summary>
        All = TerrainHeight | TerrainHoles | SurfaceAppearance | NavigationGraph
    }
}
