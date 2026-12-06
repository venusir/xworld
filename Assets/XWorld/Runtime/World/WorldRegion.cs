using System;
using UnityEngine;

namespace Venusy609.XWorld.World
{
    /// <summary>
    /// 一块世界空间区域（轴对齐包围盒，含边界）。
    /// 失效信号按区域传播：一次挖掘只影响它周围的地表与寻路节点，不应触发整张地形重算。
    /// </summary>
    public readonly struct WorldRegion
    {
        /// <summary>以最小 / 最大角点构造区域。</summary>
        /// <param name="min">最小角点。</param>
        /// <param name="max">最大角点；每个分量都必须不小于 <paramref name="min"/>。</param>
        public WorldRegion(Vector3 min, Vector3 max)
        {
            if (min.x > max.x || min.y > max.y || min.z > max.z)
            {
                throw new ArgumentException($"区域的最小角点 {min} 不能大于最大角点 {max}。", nameof(max));
            }

            Min = min;
            Max = max;
        }

        /// <summary>最小角点（含）。</summary>
        public Vector3 Min { get; }

        /// <summary>最大角点（含）。</summary>
        public Vector3 Max { get; }

        /// <summary>三轴尺寸；退化区域为 <see cref="Vector3.zero"/>。</summary>
        public Vector3 Size => Max - Min;

        /// <summary>以 <see cref="Bounds"/> 构造。</summary>
        /// <param name="bounds">源包围盒。</param>
        /// <returns>覆盖同一空间的区域。</returns>
        public static WorldRegion FromBounds(Bounds bounds)
        {
            return new WorldRegion(bounds.min, bounds.max);
        }

        /// <summary>以单点构造退化区域。</summary>
        /// <param name="point">点。</param>
        /// <returns>只包含该点的区域。</returns>
        public static WorldRegion FromPoint(Vector3 point)
        {
            return new WorldRegion(point, point);
        }

        /// <summary>转回 Unity 的包围盒。</summary>
        /// <returns>等价包围盒。</returns>
        public Bounds ToBounds()
        {
            return new Bounds((Min + Max) * 0.5f, Size);
        }

        /// <summary>扩展本区域以同时覆盖另一个区域。</summary>
        /// <param name="other">要覆盖的区域。</param>
        /// <returns>覆盖两者的最小区域。</returns>
        public WorldRegion Encapsulate(WorldRegion other)
        {
            return new WorldRegion(Vector3.Min(Min, other.Min), Vector3.Max(Max, other.Max));
        }

        /// <summary>判断两个区域是否有公共点（贴边也算重叠）。</summary>
        /// <param name="other">另一个区域。</param>
        /// <returns>重叠返回 <c>true</c>。</returns>
        public bool Overlaps(WorldRegion other)
        {
            return Min.x <= other.Max.x && Max.x >= other.Min.x
                && Min.y <= other.Max.y && Max.y >= other.Min.y
                && Min.z <= other.Max.z && Max.z >= other.Min.z;
        }

        /// <summary>判断点是否在区域内（含边界）。</summary>
        /// <param name="point">世界坐标点。</param>
        /// <returns>在区域内返回 <c>true</c>。</returns>
        public bool Contains(Vector3 point)
        {
            return point.x >= Min.x && point.x <= Max.x
                && point.y >= Min.y && point.y <= Max.y
                && point.z >= Min.z && point.z <= Max.z;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return $"WorldRegion({Min}, {Max})";
        }
    }
}
