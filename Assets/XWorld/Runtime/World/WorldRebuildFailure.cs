using System;

namespace Venusy609.XWorld.World
{
    /// <summary>一次重建失败的记录。</summary>
    public readonly struct WorldRebuildFailure
    {
        /// <summary>创建记录。</summary>
        /// <param name="targetId">重建目标标识。</param>
        /// <param name="kind">失败的产物类别。</param>
        /// <param name="error">目标抛出的异常。</param>
        public WorldRebuildFailure(string targetId, WorldInvalidation kind, Exception error)
        {
            TargetId = targetId;
            Kind = kind;
            Error = error;
        }

        /// <summary>重建目标标识。</summary>
        public string TargetId { get; }

        /// <summary>失败的产物类别。</summary>
        public WorldInvalidation Kind { get; }

        /// <summary>目标抛出的异常。</summary>
        public Exception Error { get; }
    }
}
