using System.Collections.Generic;

namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 世界构建流程中的一步。
    /// 步骤之间只通过 <see cref="WorldBuildContext"/> 交换数据，互不引用：新增一步不需要改动已有步骤，
    /// 依赖关系用 <see cref="DependsOn"/> 声明，排序由 <see cref="WorldBuildPipeline"/> 负责。
    /// </summary>
    public interface IWorldBuildStep
    {
        /// <summary>步骤唯一标识；用于声明依赖，也用于在报告里定位耗时。</summary>
        string Id { get; }

        /// <summary>必须先于本步骤执行的步骤标识；没有前置依赖时返回空集合。</summary>
        IReadOnlyList<string> DependsOn { get; }

        /// <summary>
        /// 执行本步骤。失败时直接抛异常：管线会记录失败的步骤并停止后续步骤，
        /// 半成品状态由调用方决定如何处理。
        /// </summary>
        /// <param name="context">本次构建的共享上下文。</param>
        void Execute(WorldBuildContext context);
    }
}
