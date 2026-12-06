using System;
using System.Collections.Generic;

namespace Venusy609.XWorld.World
{
    /// <summary>单个构建步骤的结局。</summary>
    public enum WorldBuildStepStatus
    {
        /// <summary>步骤执行完成。</summary>
        Succeeded,

        /// <summary>步骤抛出异常，后续步骤没有执行。</summary>
        Failed
    }

    /// <summary>一个构建步骤的执行结果。</summary>
    public readonly struct WorldBuildStepResult
    {
        /// <summary>创建结果。</summary>
        /// <param name="stepId">步骤标识。</param>
        /// <param name="duration">步骤耗时。</param>
        /// <param name="status">步骤结局。</param>
        public WorldBuildStepResult(string stepId, TimeSpan duration, WorldBuildStepStatus status)
        {
            StepId = stepId;
            Duration = duration;
            Status = status;
        }

        /// <summary>步骤标识。</summary>
        public string StepId { get; }

        /// <summary>步骤耗时（不含排序与校验）。</summary>
        public TimeSpan Duration { get; }

        /// <summary>步骤结局。</summary>
        public WorldBuildStepStatus Status { get; }
    }

    /// <summary>
    /// 一次世界构建的报告：每个已执行步骤的耗时与结局，以及失败时的步骤与异常。
    /// 报告只读——构建方无法事后改写它，避免「跑失败了但报告是绿的」。
    /// </summary>
    public sealed class WorldBuildReport
    {
        private readonly List<WorldBuildStepResult> _results = new List<WorldBuildStepResult>();

        /// <summary>按实际执行顺序排列的步骤结果。</summary>
        public IReadOnlyList<WorldBuildStepResult> Results => _results;

        /// <summary>全部步骤都成功时为 <c>true</c>。</summary>
        public bool Succeeded => FailedStepId == null;

        /// <summary>失败的步骤标识；成功时为 <c>null</c>。</summary>
        public string FailedStepId { get; private set; }

        /// <summary>导致失败异常；成功时为 <c>null</c>。</summary>
        public Exception Error { get; private set; }

        internal void AddResult(WorldBuildStepResult result)
        {
            _results.Add(result);
        }

        internal void MarkFailed(string stepId, Exception error)
        {
            FailedStepId = stepId;
            Error = error;
        }
    }
}
