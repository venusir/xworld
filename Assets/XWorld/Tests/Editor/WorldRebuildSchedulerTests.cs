using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Venusy609.XWorld.World;

namespace Venusy609.XWorld.Tests
{
    /// <summary>跨资产失效调度：合并、分发、失败与重入。</summary>
    public sealed class WorldRebuildSchedulerTests
    {
        [Test]
        public void Flush_MergesSameTargetAndKindIntoOneRebuild()
        {
            RecordingTarget target = new RecordingTarget("nav", WorldInvalidation.NavigationGraph);
            WorldRebuildScheduler scheduler = new WorldRebuildScheduler();
            scheduler.Register(target);

            WorldRegion first = new WorldRegion(new Vector3(0f, 0f, 0f), new Vector3(10f, 10f, 10f));
            WorldRegion second = new WorldRegion(new Vector3(5f, 0f, 5f), new Vector3(20f, 5f, 20f));
            scheduler.Invalidate(WorldInvalidation.NavigationGraph, first);
            scheduler.Invalidate(WorldInvalidation.NavigationGraph, second);

            Assert.That(scheduler.PendingCount, Is.EqualTo(1));
            int executed = scheduler.Flush();

            Assert.That(executed, Is.EqualTo(1));
            Assert.That(target.Requests, Has.Count.EqualTo(1));
            Assert.That(target.Requests[0].MergeCount, Is.EqualTo(2));
            Assert.That(target.Requests[0].Region.Min, Is.EqualTo(new Vector3(0f, 0f, 0f)));
            Assert.That(target.Requests[0].Region.Max, Is.EqualTo(new Vector3(20f, 10f, 20f)));
        }

        [Test]
        public void Flush_SendsOnlyHandledKinds()
        {
            RecordingTarget nav = new RecordingTarget("nav", WorldInvalidation.NavigationGraph);
            RecordingTarget surface = new RecordingTarget("surface", WorldInvalidation.SurfaceAppearance);
            WorldRebuildScheduler scheduler = new WorldRebuildScheduler();
            scheduler.Register(nav);
            scheduler.Register(surface);

            scheduler.Invalidate(WorldInvalidation.SurfaceAppearance, WorldRegion.FromPoint(Vector3.one));

            Assert.That(scheduler.Flush(), Is.EqualTo(1));
            Assert.That(nav.Requests, Is.Empty);
            Assert.That(surface.Requests, Has.Count.EqualTo(1));
        }

        [Test]
        public void Flush_DeliversCombinedKindToEveryHandledTarget()
        {
            RecordingTarget nav = new RecordingTarget("nav", WorldInvalidation.NavigationGraph);
            RecordingTarget surface = new RecordingTarget("surface", WorldInvalidation.SurfaceAppearance);
            WorldRebuildScheduler scheduler = new WorldRebuildScheduler();
            scheduler.Register(nav);
            scheduler.Register(surface);

            scheduler.Invalidate(
                WorldInvalidation.NavigationGraph | WorldInvalidation.SurfaceAppearance,
                WorldRegion.FromPoint(Vector3.zero));

            Assert.That(scheduler.Flush(), Is.EqualTo(2));
            Assert.That(nav.Requests, Has.Count.EqualTo(1));
            Assert.That(surface.Requests, Has.Count.EqualTo(1));
        }

        [Test]
        public void Invalidate_WithoutHandlerCountsAsUnhandled()
        {
            WorldRebuildScheduler scheduler = new WorldRebuildScheduler();
            scheduler.Register(new RecordingTarget("nav", WorldInvalidation.NavigationGraph));

            scheduler.Invalidate(WorldInvalidation.TerrainHoles, WorldRegion.FromPoint(Vector3.zero));

            Assert.That(scheduler.UnhandledCount, Is.EqualTo(1));
            Assert.That(scheduler.Flush(), Is.EqualTo(0));
            Assert.That(scheduler.UnhandledCount, Is.EqualTo(0));
        }

        [Test]
        public void Invalidate_DuringRebuildIsDeferredToNextFlush()
        {
            ReentrantTarget target = new ReentrantTarget();
            WorldRebuildScheduler scheduler = new WorldRebuildScheduler();
            scheduler.Register(target);
            target.Scheduler = scheduler;

            scheduler.Invalidate(WorldInvalidation.TerrainHoles, WorldRegion.FromPoint(Vector3.zero));
            int firstFlush = scheduler.Flush();

            Assert.That(firstFlush, Is.EqualTo(1));
            Assert.That(target.Calls, Is.EqualTo(1));
            Assert.That(scheduler.PendingCount, Is.EqualTo(1));

            Assert.That(scheduler.Flush(), Is.EqualTo(1));
            Assert.That(target.Calls, Is.EqualTo(2));
            Assert.That(scheduler.PendingCount, Is.EqualTo(0));
        }

        [Test]
        public void Flush_RecordsFailureAndContinuesWithOtherTargets()
        {
            WorldRebuildScheduler scheduler = new WorldRebuildScheduler();
            scheduler.Register(new ThrowingTarget("broken"));
            RecordingTarget healthy = new RecordingTarget("healthy", WorldInvalidation.NavigationGraph);
            scheduler.Register(healthy);

            scheduler.Invalidate(WorldInvalidation.NavigationGraph, WorldRegion.FromPoint(Vector3.zero));
            int executed = scheduler.Flush();

            Assert.That(executed, Is.EqualTo(1));
            Assert.That(scheduler.Failures, Has.Count.EqualTo(1));
            Assert.That(scheduler.Failures[0].TargetId, Is.EqualTo("broken"));
            Assert.That(healthy.Requests, Has.Count.EqualTo(1));
        }

        [Test]
        public void Register_RejectsDuplicateId()
        {
            WorldRebuildScheduler scheduler = new WorldRebuildScheduler();
            scheduler.Register(new RecordingTarget("dup", WorldInvalidation.NavigationGraph));

            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => scheduler.Register(new RecordingTarget("dup", WorldInvalidation.SurfaceAppearance)));

            StringAssert.Contains("dup", error.Message);
        }

        [Test]
        public void Region_EncapsulateCoversBoth()
        {
            WorldRegion a = new WorldRegion(new Vector3(-5f, 0f, -5f), new Vector3(0f, 1f, 0f));
            WorldRegion b = new WorldRegion(new Vector3(1f, -2f, 1f), new Vector3(4f, 3f, 4f));

            WorldRegion union = a.Encapsulate(b);

            Assert.That(union.Min, Is.EqualTo(new Vector3(-5f, -2f, -5f)));
            Assert.That(union.Max, Is.EqualTo(new Vector3(4f, 3f, 4f)));
            Assert.That(union.Overlaps(a), Is.True);
            Assert.That(union.Overlaps(b), Is.True);
            Assert.That(union.Contains(new Vector3(2f, 2f, 2f)), Is.True);
        }

        private sealed class RecordingTarget : IRebuildTarget
        {
            public RecordingTarget(string id, WorldInvalidation handles)
            {
                Id = id;
                Handles = handles;
            }

            public string Id { get; }

            public WorldInvalidation Handles { get; }

            public List<WorldRebuildRequest> Requests { get; } = new List<WorldRebuildRequest>();

            public void Rebuild(WorldRebuildRequest request)
            {
                Requests.Add(request);
            }
        }

        private sealed class ThrowingTarget : IRebuildTarget
        {
            public ThrowingTarget(string id)
            {
                Id = id;
            }

            public string Id { get; }

            public WorldInvalidation Handles => WorldInvalidation.NavigationGraph;

            public void Rebuild(WorldRebuildRequest request)
            {
                throw new InvalidOperationException("故意失败");
            }
        }

        private sealed class ReentrantTarget : IRebuildTarget
        {
            public string Id => "reentrant";

            public WorldInvalidation Handles => WorldInvalidation.TerrainHoles;

            public WorldRebuildScheduler Scheduler { get; set; }

            public int Calls { get; private set; }

            public void Rebuild(WorldRebuildRequest request)
            {
                Calls++;
                if (Calls == 1)
                {
                    Scheduler?.Invalidate(WorldInvalidation.TerrainHoles, WorldRegion.FromPoint(new Vector3(1f, 1f, 1f)));
                }
            }
        }
    }
}
