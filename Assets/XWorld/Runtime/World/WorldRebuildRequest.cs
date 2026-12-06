namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 重建请求：某一类产物在合并后的区域内需要重算。
    /// </summary>
    public readonly struct WorldRebuildRequest
    {
        /// <summary>创建请求。</summary>
        /// <param name="targetId">发起重建的目标标识。</param>
        /// <param name="kind">要重算的产物类别（单一标志）。</param>
        /// <param name="region">合并后的影响区域。</param>
        /// <param name="mergeCount">本请求合并了多少次失效信号。</param>
        public WorldRebuildRequest(string targetId, WorldInvalidation kind, WorldRegion region, int mergeCount)
        {
            TargetId = targetId;
            Kind = kind;
            Region = region;
            MergeCount = mergeCount;
        }

        /// <summary>发起重建的目标标识。</summary>
        public string TargetId { get; }

        /// <summary>要重算的产物类别。</summary>
        public WorldInvalidation Kind { get; }

        /// <summary>合并后的影响区域；同一区域内的多次失效已被合并为一次。</summary>
        public WorldRegion Region { get; }

        /// <summary>本请求合并的失效信号数量；小于 2 表示没有发生合并。</summary>
        public int MergeCount { get; }

        /// <inheritdoc />
        public override string ToString()
        {
            return $"WorldRebuildRequest({TargetId}, {Kind}, {Region}, 合并 {MergeCount} 次)";
        }
    }
}
