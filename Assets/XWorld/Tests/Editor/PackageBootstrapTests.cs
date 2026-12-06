using System;
using System.Reflection;
using NUnit.Framework;

namespace Venusy609.XWorld.Tests
{
    /// <summary>
    /// 骨架冒烟测试：证明包内测试程序集确实被编译并执行，且运行时程序集参与加载。
    /// 第一个功能模块落地后，这里的断言可以删掉——它的唯一职责是让「测试通道是否接通」可判定。
    /// </summary>
    public sealed class PackageBootstrapTests
    {
        /// <summary>
        /// 运行时程序集应在当前 AppDomain 中；找不到说明 asmdef 未被导入或测试程序集没有引用它。
        /// </summary>
        [Test]
        public void RuntimeAssembly_IsLoaded()
        {
            bool found = false;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (string.Equals(assembly.GetName().Name, "Venusy609.XWorld", StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }

            Assert.That(found, Is.True, "找不到 Venusy609.XWorld 程序集：包内 Runtime asmdef 没有被 Unity 导入。");
        }
    }
}
