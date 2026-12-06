using System;
using System.Collections.Generic;

namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 跨资产失效调度器：把「哪里变了」合并成「谁该重算」，并保证重建不会互相触发成死循环。
    /// 一次挖掘 → <see cref="Invalidate"/> 记下被改动的区域 → 同一帧末尾 <see cref="Flush"/> 统一重建。
    /// 同一目标 + 同一类别的多条失效在 flush 前被合并成一次调用，区域取并集：
    /// 区域内重算 N 次与合并后重算 1 次的结果相同，但前者是 N 倍开销。
    /// </summary>
    public sealed class WorldRebuildScheduler
    {
        private static readonly WorldInvalidation[] SingleKinds =
        {
            WorldInvalidation.TerrainHeight,
            WorldInvalidation.TerrainHoles,
            WorldInvalidation.SurfaceAppearance,
            WorldInvalidation.NavigationGraph
        };

        private readonly List<IRebuildTarget> _targets = new List<IRebuildTarget>();
        private readonly Dictionary<(string TargetId, WorldInvalidation Kind), PendingRebuild> _pending =
            new Dictionary<(string, WorldInvalidation), PendingRebuild>();

        private readonly List<WorldRebuildFailure> _failures = new List<WorldRebuildFailure>();
        private int _unhandledCount;

        /// <summary>已注册的重建目标（注册顺序，也是 flush 的执行顺序）。</summary>
        public IReadOnlyList<IRebuildTarget> Targets => _targets;

        /// <summary>上一次 flush 中失败的重建；每次 flush 开始时清空。</summary>
        public IReadOnlyList<WorldRebuildFailure> Failures => _failures;

        /// <summary>待处理的重建条目数（目标 + 类别的组合数，已合并）。</summary>
        public int PendingCount => _pending.Count;

        /// <summary>自上次 flush 起，没有任何目标负责的失效信号数量。</summary>
        public int UnhandledCount => _unhandledCount;

        /// <summary>注册重建目标。</summary>
        /// <param name="target">目标，不能为 <c>null</c>，<see cref="IRebuildTarget.Id"/> 不能重复。</param>
        public void Register(IRebuildTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (string.IsNullOrEmpty(target.Id))
            {
                throw new ArgumentException("重建目标的 Id 不能为空。", nameof(target));
            }

            foreach (IRebuildTarget existing in _targets)
            {
                if (string.Equals(existing.Id, target.Id, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"[World] 重建目标 Id 重复：'{target.Id}'。请给每个目标一个唯一 Id。");
                }
            }

            _targets.Add(target);
        }

        /// <summary>
        /// 记下一次失效。只记录、不重算——重算发生在 <see cref="Flush"/>。
        /// 同一目标同一类别的区域会与本帧已有的待处理区域合并。
        /// </summary>
        /// <param name="kind">失效类别，至少一个位。</param>
        /// <param name="region">受影响的区域（世界空间）。</param>
        public void Invalidate(WorldInvalidation kind, WorldRegion region)
        {
            if (kind == WorldInvalidation.None)
            {
                throw new ArgumentException("失效类别不能为空。", nameof(kind));
            }

            foreach (WorldInvalidation single in SingleKinds)
            {
                if ((kind & single) != single)
                {
                    continue;
                }

                bool handled = false;
                foreach (IRebuildTarget target in _targets)
                {
                    if ((target.Handles & single) != single)
                    {
                        continue;
                    }

                    handled = true;
                    (string, WorldInvalidation) pendingKey = (target.Id, single);
                    if (_pending.TryGetValue(pendingKey, out PendingRebuild existing))
                    {
                        _pending[pendingKey] = new PendingRebuild(existing.Region.Encapsulate(region), existing.MergeCount + 1);
                    }
                    else
                    {
                        _pending.Add(pendingKey, new PendingRebuild(region, 1));
                    }
                }

                if (!handled)
                {
                    _unhandledCount++;
                }
            }
        }

        /// <summary>
        /// 执行所有待处理的重建，返回成功执行的重建次数（目标 + 类别各算一次，已合并）。
        /// 目标抛异常时记录到 <see cref="Failures"/> 并继续执行其余目标：一个寻路图重建失败不应让地表也不更新。
        /// flush 期间目标再次调用 <see cref="Invalidate"/> 只会进入下一轮，不会在本轮被递归执行。
        /// </summary>
        /// <returns>成功执行的重建次数。</returns>
        public int Flush()
        {
            _failures.Clear();
            _unhandledCount = 0;

            if (_pending.Count == 0)
            {
                return 0;
            }

            Dictionary<(string, WorldInvalidation), PendingRebuild> batch =
                new Dictionary<(string, WorldInvalidation), PendingRebuild>(_pending);
            _pending.Clear();

            int executed = 0;
            foreach (IRebuildTarget target in _targets)
            {
                foreach (WorldInvalidation kind in SingleKinds)
                {
                    if ((target.Handles & kind) != kind)
                    {
                        continue;
                    }

                    if (!batch.TryGetValue((target.Id, kind), out PendingRebuild entry))
                    {
                        continue;
                    }

                    WorldRebuildRequest request = new WorldRebuildRequest(target.Id, kind, entry.Region, entry.MergeCount);
                    try
                    {
                        target.Rebuild(request);
                        executed++;
                    }
                    catch (Exception exception)
                    {
                        _failures.Add(new WorldRebuildFailure(target.Id, kind, exception));
                    }
                }
            }

            return executed;
        }

        /// <summary>丢弃所有待处理的失效与失败记录（例如整世界重建前的复位）。</summary>
        public void Clear()
        {
            _pending.Clear();
            _failures.Clear();
            _unhandledCount = 0;
        }

        private readonly struct PendingRebuild
        {
            public PendingRebuild(WorldRegion region, int mergeCount)
            {
                Region = region;
                MergeCount = mergeCount;
            }

            public WorldRegion Region { get; }

            public int MergeCount { get; }
        }
    }
}
