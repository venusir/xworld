using System;
using System.Collections.Generic;
using System.Threading;

namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 一次世界构建的共享上下文：步骤之间用它传递数据（例如上一步生成的地形句柄），
    /// 也用它共享取消令牌。
    /// 键是字符串，值是装箱的任意对象；取用方必须自己保证写入与读取的类型一致。
    /// </summary>
    public sealed class WorldBuildContext
    {
        private readonly Dictionary<string, object> _items = new Dictionary<string, object>(StringComparer.Ordinal);

        /// <summary>创建上下文。</summary>
        /// <param name="cancellationToken">贯穿整条构建流程的取消令牌。</param>
        public WorldBuildContext(CancellationToken cancellationToken = default)
        {
            CancellationToken = cancellationToken;
        }

        /// <summary>贯穿整条构建流程的取消令牌。</summary>
        public CancellationToken CancellationToken { get; }

        /// <summary>写入一个值；同键覆盖。</summary>
        /// <param name="key">非空的键。</param>
        /// <param name="value">要写入的值。</param>
        public void Set<T>(string key, T value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("键不能为空。", nameof(key));
            }

            _items[key] = value;
        }

        /// <summary>按键读取值。</summary>
        /// <param name="key">非空的键。</param>
        /// <param name="value">读取到的值；键不存在或类型不符时为 <c>default</c>。</param>
        /// <returns>键存在且类型匹配时返回 <c>true</c>。</returns>
        public bool TryGet<T>(string key, out T value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("键不能为空。", nameof(key));
            }

            if (_items.TryGetValue(key, out object stored) && stored is T typed)
            {
                value = typed;
                return true;
            }

            value = default;
            return false;
        }

        /// <summary>移除一个键；用于在步骤失败后让重试从干净状态开始。</summary>
        /// <param name="key">非空的键。</param>
        /// <returns>确实移除了返回 <c>true</c>。</returns>
        public bool Remove(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("键不能为空。", nameof(key));
            }

            return _items.Remove(key);
        }
    }
}
