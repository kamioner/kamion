using System;
using System.IO;
using NUnit.Framework;
using TileLab;
using Unity.Collections;
using UnityEngine;

namespace Game.Tests
{
    public sealed class KtlContractTests
    {
        [Test]
        public void ReaderRejectsTruncatedHeader()
        {
            Assert.Throws<InvalidDataException>(() => KtlReader.Validate(new byte[1], 0, 0, new byte[32]));
        }

        [Test]
        public void TerrainRejectsEmptyGridBeforeWritingMesh()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TerrainJobs.Schedule(default, 0, 1, default));
        }

        [Test]
        public void RoadKeepsCrownAndSignedGrades()
        {
            var s = new RoadJobs.Station
            {
                axis = Vector3.up, right = Vector2.right,
                left = new RoadJobs.Side { halfWidth = 2, laneWidth = 2, grade = -0.125f },
                rightSide = new RoadJobs.Side { halfWidth = 4, laneWidth = 4, grade = -0.125f }
            };
            Assert.AreEqual(s.axis, RoadJobs.Sample(s, RoadJobs.Crown).position);
            Assert.AreEqual(new Vector3(-2, .75f, 0), RoadJobs.Sample(s, RoadJobs.Crown - 1).position);
            Assert.AreEqual(new Vector3(4, .5f, 0), RoadJobs.Sample(s, RoadJobs.Crown + 1).position);
        }

        [Test]
        public void JunctionRejectsMissingScratchAndClearsOutput()
        {
            using var edges = new NativeArray<JunctionJobs.Edge>(1, Allocator.Temp);
            using var rows = new NativeArray<long>(1, Allocator.Temp);
            using var status = new NativeArray<int>(1, Allocator.Temp);
            using var output = new NativeList<JunctionJobs.Triangle>(Allocator.Temp);
            output.Add(default);
            var job = new JunctionJobs { Edges = edges, Rows = rows, Status = status, Output = output };
            job.Execute();
            Assert.AreEqual(JunctionJobs.InvalidInput, status[0]);
            Assert.AreEqual(0, output.Length);
        }

        [Test]
        public void BuildingSkipsRoofBelowEaves()
        {
            using var houses = new NativeArray<BuildingJobs.House>(
                new[] { new BuildingJobs.House { Eave = 2, Ridge = 1, RingCount = 1 } }, Allocator.Temp);
            using var triangles = new NativeList<BuildingJobs.Triangle>(Allocator.Temp);
            var job = new BuildingJobs { Houses = houses, Triangles = triangles };
            job.Execute();
            Assert.AreEqual(0, triangles.Length);
        }

        [Test]
        public void PointsRequireLibrary()
        {
            Assert.Throws<ArgumentException>(() => PointRenderer.Build(null,
                Array.Empty<PointRenderer.PointRun>(), Array.Empty<Matrix4x4>()));
        }

        [Test]
        public void ContactRejectsIncompleteProfile()
        {
            var part = new ContactStrip.Part(1, 0, new ContactStrip.Point[1]);
            Assert.Throws<ArgumentException>(() => new ContactStrip(new[] { part }));
        }

        [Test]
        public void SchedulerRequiresStagingRoot()
        {
            Assert.Throws<ArgumentNullException>(() => new TileScheduler(null));
        }

        [Test]
        public void ProviderRequiresBuildCallback()
        {
            Assert.Throws<ArgumentNullException>(() => new KtlProvider(null, 1, 1));
        }

        [Test]
        public void SaveMapRejectsMissingSafeStart()
        {
            Assert.Throws<ArgumentException>(() =>
                new TileSaveMap(1, "test", Array.Empty<TileSaveMap.Segment>(), 1, 0));
        }
    }
}
