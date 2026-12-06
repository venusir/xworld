# World — 世界构建编排

把「生成地形 → 挖洞 → 上色 → 配天空 → 重建寻路图」这类跨资产流程拆成可排序、可计时、可单独失败的步骤。

本模块只定义**顺序与契约**，不实现任何具体步骤：MapMagic 2、Digger Pro、MicroSplat、Enviro 3、A\* 各自的行为留在各自的适配器里，
步骤之间通过 `WorldBuildContext` 交换数据，互不引用。

## 用法

```csharp
var pipeline = new WorldBuildPipeline()
    .Add(new GenerateTerrainStep())
    .Add(new PaintSurfaceStep())      // DependsOn = { "terrain/generate" }
    .Add(new BuildNavGraphStep());    // DependsOn = { "surface/paint" }

WorldBuildReport report = pipeline.Execute(new WorldBuildContext(cancellationToken));
if (!report.Succeeded)
{
    Debug.LogError($"[World] 步骤 {report.FailedStepId} 失败：{report.Error}");
}
```

步骤实现：

```csharp
internal sealed class GenerateTerrainStep : IWorldBuildStep
{
    public string Id => "terrain/generate";
    public IReadOnlyList<string> DependsOn => System.Array.Empty<string>();

    public void Execute(WorldBuildContext context)
    {
        // 具体调用留在适配器程序集里
        context.Set("terrain/generate", generated);
    }
}
```

## 契约

- **Id 唯一**，非空；重复注册在 `Execute` 时抛 `InvalidOperationException`。
- **DependsOn 必须已注册**；缺步骤时在 `Execute` 时报出缺失的名字，提示补注册或删依赖，而不是悄悄跳过。
- **循环依赖**在 `Execute` 时被检出，报出卡住的步骤集合。
- **排序在每次 `Execute` 时重新计算**：可以在构建前按资产是否安装裁剪步骤，不需要重建管线。
- **同层按注册顺序执行**：两次构建的报告可以逐行对比。
- **失败即停**：某步抛异常时，报告记录该步骤与异常、`Succeeded == false`，后续步骤不执行；异常不向上抛，由调用方从报告判断。
- **取消**：`WorldBuildContext.CancellationToken` 被请求时，在下一步开始前停下并记为 `OperationCanceledException`。

## 设计取舍

- **不用 ScriptableObject 图**：构建顺序是代码里的依赖声明，放进资产会导致「改了顺序要重连节点」，且 diff 不可读。
  需要可视化时，按 `DependsOn` 画图即可，数据在代码里。
- **不内置并行**：五个资产都要求主线程接触 Unity 对象；并行只能出现在适配器内部的纯计算段（例如高度图生成），
  本模块不替适配器做决定。
- **失败不自动回滚**：地形写入是破坏性的，回滚需要各资产各自的撤销路径；宁可让调用方看到失败的步骤，从保存点重建。

## 已知限制

- 同步执行，没有进度回调；长步骤的进度由适配器自己上报。
- 没有编辑器窗口；报告目前只有代码接口。
