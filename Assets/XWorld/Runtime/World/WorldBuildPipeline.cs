using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 世界构建管线：按步骤声明的依赖关系排出执行顺序，依次执行并计时。
    /// 排序在每次 <see cref="Execute"/> 时重新计算，因此可以在构建前增删步骤（例如按资产是否安装裁剪）。
    /// 顺序是确定的：同时满足依赖时保持注册顺序，便于对照两次构建的差异。
    /// </summary>
    public sealed class WorldBuildPipeline
    {
        private readonly List<IWorldBuildStep> _steps = new List<IWorldBuildStep>();

        /// <summary>已注册的步骤（注册顺序）。</summary>
        public IReadOnlyList<IWorldBuildStep> Steps => _steps;

        /// <summary>注册一步；同一个实例重复注册会被 <see cref="Execute"/> 的校验拒绝。</summary>
        /// <param name="step">待注册的步骤，不能为 <c>null</c>。</param>
        /// <returns>本管线，便于链式注册。</returns>
        public WorldBuildPipeline Add(IWorldBuildStep step)
        {
            if (step == null)
            {
                throw new ArgumentNullException(nameof(step));
            }

            _steps.Add(step);
            return this;
        }

        /// <summary>清空已注册的步骤。</summary>
        public void Clear()
        {
            _steps.Clear();
        }

        /// <summary>
        /// 校验依赖并执行全部步骤。
        /// 校验失败（Id 重复、依赖未注册、循环依赖）时抛 <see cref="InvalidOperationException"/>，
        /// 并且一步都不会执行；步骤自身抛异常时记录到报告并停止后续步骤，异常不向上抛。
        /// </summary>
        /// <param name="context">本次构建的共享上下文，不能为 <c>null</c>。</param>
        /// <returns>执行报告。</returns>
        public WorldBuildReport Execute(WorldBuildContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            List<IWorldBuildStep> ordered = SortSteps();
            WorldBuildReport report = new WorldBuildReport();

            foreach (IWorldBuildStep step in ordered)
            {
                if (context.CancellationToken.IsCancellationRequested)
                {
                    report.MarkFailed(step.Id, new OperationCanceledException(context.CancellationToken));
                    return report;
                }

                Stopwatch stopwatch = Stopwatch.StartNew();
                try
                {
                    step.Execute(context);
                }
                catch (Exception exception)
                {
                    stopwatch.Stop();
                    report.AddResult(new WorldBuildStepResult(step.Id, stopwatch.Elapsed, WorldBuildStepStatus.Failed));
                    report.MarkFailed(step.Id, exception);
                    return report;
                }

                stopwatch.Stop();
                report.AddResult(new WorldBuildStepResult(step.Id, stopwatch.Elapsed, WorldBuildStepStatus.Succeeded));
            }

            return report;
        }

        private List<IWorldBuildStep> SortSteps()
        {
            Dictionary<string, IWorldBuildStep> byId = new Dictionary<string, IWorldBuildStep>(_steps.Count, StringComparer.Ordinal);
            Dictionary<string, int> insertionIndex = new Dictionary<string, int>(_steps.Count, StringComparer.Ordinal);

            for (int i = 0; i < _steps.Count; i++)
            {
                IWorldBuildStep step = _steps[i];
                string id = step.Id;
                if (string.IsNullOrEmpty(id))
                {
                    throw new InvalidOperationException($"[World] 第 {i} 个构建步骤的 Id 为空。");
                }

                if (byId.ContainsKey(id))
                {
                    throw new InvalidOperationException($"[World] 构建步骤 Id 重复：'{id}'。请给每一步一个唯一 Id。");
                }

                byId.Add(id, step);
                insertionIndex.Add(id, i);
            }

            Dictionary<string, int> remaining = new Dictionary<string, int>(byId.Count, StringComparer.Ordinal);
            Dictionary<string, List<string>> dependents = new Dictionary<string, List<string>>(byId.Count, StringComparer.Ordinal);

            foreach (KeyValuePair<string, IWorldBuildStep> pair in byId)
            {
                IReadOnlyList<string> dependencies = pair.Value.DependsOn;
                int count = 0;

                if (dependencies != null)
                {
                    foreach (string dependency in dependencies)
                    {
                        if (!byId.ContainsKey(dependency))
                        {
                            throw new InvalidOperationException(
                                $"[World] 构建步骤 '{pair.Key}' 依赖的步骤 '{dependency}' 未注册。请先注册它，或从 DependsOn 中移除。");
                        }

                        if (!dependents.TryGetValue(dependency, out List<string> list))
                        {
                            list = new List<string>();
                            dependents.Add(dependency, list);
                        }

                        list.Add(pair.Key);
                        count++;
                    }
                }

                remaining.Add(pair.Key, count);
            }

            List<IWorldBuildStep> ordered = new List<IWorldBuildStep>(byId.Count);
            SortedSet<int> ready = new SortedSet<int>(Comparer<int>.Default);

            foreach (KeyValuePair<string, int> pair in remaining)
            {
                if (pair.Value == 0)
                {
                    ready.Add(insertionIndex[pair.Key]);
                }
            }

            while (ready.Count > 0)
            {
                int index = ready.Min;
                ready.Remove(index);
                IWorldBuildStep step = _steps[index];
                ordered.Add(step);

                if (!dependents.TryGetValue(step.Id, out List<string> list))
                {
                    continue;
                }

                foreach (string dependent in list)
                {
                    int left = remaining[dependent] - 1;
                    remaining[dependent] = left;
                    if (left == 0)
                    {
                        ready.Add(insertionIndex[dependent]);
                    }
                }
            }

            if (ordered.Count != byId.Count)
            {
                List<string> stuck = new List<string>();
                foreach (KeyValuePair<string, int> pair in remaining)
                {
                    if (pair.Value > 0)
                    {
                        stuck.Add(pair.Key);
                    }
                }

                throw new InvalidOperationException(
                    $"[World] 构建步骤存在循环依赖：{string.Join("、", stuck)}。请断开其中一条 DependsOn。");
            }

            return ordered;
        }
    }
}
