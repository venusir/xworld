namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 某一类世界产物的重建目标（适配器的入口）。
    /// 例如「A\* 寻路图」声明只关心 <see cref="WorldInvalidation.NavigationGraph"/>，
    /// 调度器就只把这类失效发给它。
    /// </summary>
    public interface IRebuildTarget
    {
        /// <summary>目标的唯一标识；用于合并同一目标的多条失效。</summary>
        string Id { get; }

        /// <summary>本目标负责的失效类别。</summary>
        WorldInvalidation Handles { get; }

        /// <summary>
        /// 重算。会连续收到多个请求（每个类别一次），每次的 <see cref="WorldRebuildRequest.Region"/> 是多次失效的合并结果。
        /// 实现必须自行确认区域是否值得重算——大面积重算比多次小范围重算更贵，调度器不判断这一点。
        /// </summary>
        /// <param name="request">合并后的重建请求。</param>
        void Rebuild(WorldRebuildRequest request);
    }
}
