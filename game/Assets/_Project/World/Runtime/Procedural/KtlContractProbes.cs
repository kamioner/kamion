#if UNITY_EDITOR
using System;
using Unity.Collections;
using UnityEngine;

namespace TileLab
{
    internal static class KtlContractProbes
    {
        public static void ReaderRejectsTruncatedHeader()
        {
            KtlReader.Validate(new byte[1], 0, 0, new byte[32]);
        }

        public static void TerrainRejectsEmptyGridBeforeWritingMesh()
        {
            TerrainJobs.Schedule(default, 0, 1, default);
        }

        public static void RoadKeepsCrownAndSignedGrades()
        {
            var s = new RoadJobs.Station
            {
                axis = Vector3.up, right = Vector2.right,
                left = new RoadJobs.Side { halfWidth = 2, laneWidth = 2, grade = -0.125f },
                rightSide = new RoadJobs.Side { halfWidth = 4, laneWidth = 4, grade = -0.125f }
            };
            if (s.axis != RoadJobs.Sample(s, RoadJobs.Crown).position) throw new InvalidOperationException("Unexpected KTL result");
            if (new Vector3(-2, .75f, 0) != RoadJobs.Sample(s, RoadJobs.Crown - 1).position) throw new InvalidOperationException("Unexpected KTL result");
            if (new Vector3(4, .5f, 0) != RoadJobs.Sample(s, RoadJobs.Crown + 1).position) throw new InvalidOperationException("Unexpected KTL result");
        }

        public static void JunctionRejectsMissingScratchAndClearsOutput()
        {
            using var edges = new NativeArray<JunctionJobs.Edge>(1, Allocator.Temp);
            using var rows = new NativeArray<long>(1, Allocator.Temp);
            using var status = new NativeArray<int>(1, Allocator.Temp);
            using var output = new NativeList<JunctionJobs.Triangle>(Allocator.Temp);
            output.Add(default);
            var job = new JunctionJobs { Edges = edges, Rows = rows, Status = status, Output = output };
            job.Execute();
            if (JunctionJobs.InvalidInput != status[0]) throw new InvalidOperationException("Unexpected KTL result");
            if (0 != output.Length) throw new InvalidOperationException("Unexpected KTL result");
        }

        public static void BuildingSkipsRoofBelowEaves()
        {
            using var houses = new NativeArray<BuildingJobs.House>(
                new[] { new BuildingJobs.House { Eave = 2, Ridge = 1, RingCount = 1 } }, Allocator.Temp);
            using var triangles = new NativeList<BuildingJobs.Triangle>(Allocator.Temp);
            var job = new BuildingJobs { Houses = houses, Triangles = triangles };
            job.Execute();
            if (0 != triangles.Length) throw new InvalidOperationException("Unexpected KTL result");
        }

        public static void PointsRequireLibrary()
        {
            PointRenderer.Build(null,
                Array.Empty<PointRenderer.PointRun>(), Array.Empty<Matrix4x4>());
        }

        public static void ContactRejectsIncompleteProfile()
        {
            var part = new ContactStrip.Part(1, 0, new ContactStrip.Point[1]);
            new ContactStrip(new[] { part });
        }

        public static void SchedulerRequiresStagingRoot()
        {
            new TileScheduler(null);
        }

        public static void ProviderRequiresBuildCallback()
        {
            new KtlProvider(null, 1, 1);
        }

        public static void SaveMapRejectsMissingSafeStart()
        {
            new TileSaveMap(1, "test", Array.Empty<TileSaveMap.Segment>(), 1, 0);
        }
    }
}

#endif
