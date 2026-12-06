using System;
using System.Collections.Generic;
using NUnit.Framework;
using Venusy609.XWorld.World;

namespace Venusy609.XWorld.Tests
{
    /// <summary>世界构建管线的排序、失败与校验行为。</summary>
    public sealed class WorldBuildPipelineTests
    {
        [Test]
        public void Execute_RunsStepsInDependencyOrder()
        {
            List<string> log = new List<string>();
            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new RecordingStep("c", log, "b"))
                .Add(new RecordingStep("a", log))
                .Add(new RecordingStep("b", log, "a"));

            WorldBuildReport report = pipeline.Execute(new WorldBuildContext());

            Assert.That(report.Succeeded, Is.True);
            Assert.That(log, Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void Execute_KeepsRegistrationOrderWhenNoDependency()
        {
            List<string> log = new List<string>();
            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new RecordingStep("b", log))
                .Add(new RecordingStep("a", log))
                .Add(new RecordingStep("c", log));

            pipeline.Execute(new WorldBuildContext());

            Assert.That(log, Is.EqualTo(new[] { "b", "a", "c" }));
        }

        [Test]
        public void Execute_ReportsFailureAndStopsFollowingSteps()
        {
            List<string> log = new List<string>();
            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new RecordingStep("a", log))
                .Add(new ThrowingStep("b"))
                .Add(new RecordingStep("c", log));

            WorldBuildReport report = pipeline.Execute(new WorldBuildContext());

            Assert.That(report.Succeeded, Is.False);
            Assert.That(report.FailedStepId, Is.EqualTo("b"));
            Assert.That(report.Error, Is.TypeOf<InvalidOperationException>());
            Assert.That(log, Is.EqualTo(new[] { "a" }));
            Assert.That(report.Results, Has.Count.EqualTo(2));
            Assert.That(report.Results[1].Status, Is.EqualTo(WorldBuildStepStatus.Failed));
        }

        [Test]
        public void Execute_SharesValuesBetweenSteps()
        {
            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new WritingStep("writer", "terrain/heightmap", "payload"))
                .Add(new ReadingStep("reader", "terrain/heightmap", "payload"));

            WorldBuildReport report = pipeline.Execute(new WorldBuildContext());

            Assert.That(report.Succeeded, Is.True);
            Assert.That(report.Results, Has.Count.EqualTo(2));
        }

        [Test]
        public void Execute_ThrowsOnDuplicateId()
        {
            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new RecordingStep("dup", new List<string>()))
                .Add(new RecordingStep("dup", new List<string>()));

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => pipeline.Execute(new WorldBuildContext()));

            StringAssert.Contains("dup", error.Message);
        }

        [Test]
        public void Execute_ThrowsOnMissingDependency()
        {
            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new RecordingStep("a", new List<string>(), "missing"));

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => pipeline.Execute(new WorldBuildContext()));

            StringAssert.Contains("missing", error.Message);
        }

        [Test]
        public void Execute_ThrowsOnCycle()
        {
            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new RecordingStep("a", new List<string>(), "b"))
                .Add(new RecordingStep("b", new List<string>(), "a"));

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => pipeline.Execute(new WorldBuildContext()));

            StringAssert.Contains("循环依赖", error.Message);
        }

        [Test]
        public void Execute_StopsBeforeNextStepWhenCancelled()
        {
            List<string> log = new List<string>();
            System.Threading.CancellationTokenSource source = new System.Threading.CancellationTokenSource();
            source.Cancel();

            WorldBuildPipeline pipeline = new WorldBuildPipeline()
                .Add(new RecordingStep("a", log));

            WorldBuildReport report = pipeline.Execute(new WorldBuildContext(source.Token));

            Assert.That(report.Succeeded, Is.False);
            Assert.That(report.Error, Is.TypeOf<OperationCanceledException>());
            Assert.That(log, Is.Empty);
        }

        private sealed class RecordingStep : IWorldBuildStep
        {
            private readonly List<string> _log;

            public RecordingStep(string id, List<string> log, params string[] dependsOn)
            {
                Id = id;
                _log = log;
                DependsOn = dependsOn ?? Array.Empty<string>();
            }

            public string Id { get; }

            public IReadOnlyList<string> DependsOn { get; }

            public void Execute(WorldBuildContext context)
            {
                _log.Add(Id);
            }
        }

        private sealed class ThrowingStep : IWorldBuildStep
        {
            public ThrowingStep(string id)
            {
                Id = id;
            }

            public string Id { get; }

            public IReadOnlyList<string> DependsOn => Array.Empty<string>();

            public void Execute(WorldBuildContext context)
            {
                throw new InvalidOperationException("故意失败");
            }
        }

        private sealed class WritingStep : IWorldBuildStep
        {
            private readonly string _key;
            private readonly object _value;

            public WritingStep(string id, string key, object value)
            {
                Id = id;
                _key = key;
                _value = value;
            }

            public string Id { get; }

            public IReadOnlyList<string> DependsOn => Array.Empty<string>();

            public void Execute(WorldBuildContext context)
            {
                context.Set(_key, _value);
            }
        }

        private sealed class ReadingStep : IWorldBuildStep
        {
            private readonly string _key;
            private readonly object _expected;

            public ReadingStep(string id, string key, object expected)
            {
                Id = id;
                _key = key;
                _expected = expected;
            }

            public string Id { get; }

            public IReadOnlyList<string> DependsOn => Array.Empty<string>();

            public void Execute(WorldBuildContext context)
            {
                if (!context.TryGet<object>(_key, out object value))
                {
                    throw new InvalidOperationException($"键 {_key} 未写入。");
                }

                if (!Equals(value, _expected))
                {
                    throw new InvalidOperationException($"键 {_key} 的值不是预期值。");
                }
            }
        }
    }
}
