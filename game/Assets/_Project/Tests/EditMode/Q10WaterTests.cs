using System;
using System.Collections.Generic;
using NUnit.Framework;
using TileLab;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Q10WaterTests
    {
        static void Ring(KtlWater water, int x, int z, int w, int h, bool hole = false)
        {
            int u = x + w, v = z + h;
            if (!hole)
            {
                water.Edge(x, z, x, v);
                water.Edge(x, v, u, v);
                water.Edge(u, v, u, z);
                water.Edge(u, z, x, z);
            }
            else
            {
                water.Edge(x, z, u, z);
                water.Edge(u, z, u, v);
                water.Edge(u, v, x, v);
                water.Edge(x, v, x, z);
            }
        }

        static (Vector3[] ground, int[] tris) Plane(float x0, float z0, float x1, float z1, int nx, int nz)
        {
            var g = new Vector3[(nx + 1) * (nz + 1)];
            for (int j = 0; j <= nz; j++)
            {
                float z = Mathf.Lerp(z0, z1, j / (float)nz);
                for (int i = 0; i <= nx; i++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)nx);
                    g[j * (nx + 1) + i] = new Vector3(x, 100f, z);
                }
            }
            var t = new int[nx * nz * 6];
            int k = 0;
            for (int j = 0; j < nz; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i;
                    t[k++] = a; t[k++] = a + nx + 1; t[k++] = a + 1;
                    t[k++] = a + 1; t[k++] = a + nx + 1; t[k++] = a + nx + 2;
                }
            }
            return (g, t);
        }

        [Test]
        public void ResourceTemplateUsesWorldWaterShaderAndProperties()
        {
            Material created = null;
            foreach (var _ in Q10Water.LoadMaterial(false, m => created = m)) { }
            Assert.NotNull(created);
            try
            {
                Q10Water.VerifyMaterial(created);
                Assert.AreEqual(Q10Water.ShaderName, created.shader.name);
                Assert.Less(created.renderQueue, 2501);
                Assert.IsTrue(created.enableInstancing);
                Assert.AreEqual(Q10Water.RippleScale, created.GetFloat("_RippleScale"), 1e-4f);
                Assert.AreEqual(Q10Water.RippleStrength, created.GetFloat("_RippleStrength"), 1e-4f);
                Assert.AreEqual(Q10Water.Reflect, created.GetFloat("_Reflect"), 1e-4f);
                Assert.AreEqual(Q10Water.ReflectLow, created.GetFloat("_ReflectLow"), 1e-4f);
                Assert.AreEqual(Q10Water.Extinction, created.GetFloat("_Extinction"), 1e-4f);
                Assert.AreEqual(Q10Water.GustScale, created.GetFloat("_GustScale"), 1e-4f);
                Assert.AreEqual(Q10Water.GustAmount, created.GetFloat("_GustAmount"), 1e-4f);
                Assert.AreEqual(Q10Water.BankHorizon, created.GetFloat("_BankHorizon"), 1e-4f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(created);
            }
        }

        [Test]
        public void LakeShoreMaskSpans8mAndIgnoresTileBorder()
        {
            // Lake touching west tile border (x=0), extending 24 m east (600 units) and 24 m north (600 units).
            var water = new KtlWater();
            water.BeginFace();
            Ring(water, 0, 2500, 600, 600);
            water.EndFace();

            var index = Q10Water.BuildShoreIndex(water);
            Assert.Greater(index.SegmentCount, 0);
            // West border (x=0 -> localX=-1024) must NOT register as shore.
            double westDeep = index.ShoreDistanceM(-1024.0, -912.0);
            Assert.AreEqual(Q10Water.ShoreRangeM, westDeep, 0.05);
            // Interior deep (> 8 m from true shore) must clamp to 8 m.
            double centre = index.ShoreDistanceM(-1012.0, -912.0);
            Assert.AreEqual(Q10Water.ShoreRangeM, centre, 0.05);
            // True east bank (x=600 -> localX=-1000): distance matches offset.
            Assert.AreEqual(0.0, index.ShoreDistanceM(-1000.0, -912.0), 0.05);
            Assert.AreEqual(2.0, index.ShoreDistanceM(-1002.0, -912.0), 0.05);
            Assert.AreEqual(5.0, index.ShoreDistanceM(-1005.0, -912.0), 0.05);

            var c0 = Q10Water.EncodeColor(0.0);
            var c4 = Q10Water.EncodeColor(4.0);
            var c8 = Q10Water.EncodeColor(8.0);
            Assert.AreEqual(0, c0.r);
            Assert.Less(c0.g, c4.g);
            // Depth reaches MaxDepthM before 4 m. Shore distance still grows to 8 m.
            Assert.Less(Q10Water.EncodeColor(2.0).g, c4.g);
            Assert.AreEqual(c4.g, c8.g);
            Assert.AreEqual(System.Math.Round(255 * Q10Water.MaxDepthM / Q10Water.DepthScaleM), c8.g);
            Assert.Less(c4.r, c8.r);
            Assert.AreEqual(255, c8.r);
            Assert.AreEqual(Q10Water.NeutralFlow, c0.b);
            Assert.AreEqual(Q10Water.NeutralFlow, c0.a);
        }

        [Test]
        public void RiverChunkSplitProducesIdenticalShoreMask()
        {
            // 16 m wide river running diagonally/vertically across a chunk split at z = -960.
            var water = new KtlWater();
            water.BeginFace();
            Ring(water, 2500, 1200, 400, 1200);
            water.EndFace();

            var index = Q10Water.BuildShoreIndex(water);
            // Evaluate single combined mesh vs two split chunks along the seam at z = -952.
            var (gAll, tAll) = Plane(-924, -976, -908, -928, 4, 12);
            var (gA, tA) = Plane(-924, -976, -908, -952, 4, 6);
            var (gB, tB) = Plane(-924, -952, -908, -928, 4, 6);

            var vAll = new List<Vector3>(); var iAll = new List<int>();
            var vA = new List<Vector3>(); var iA = new List<int>();
            var vB = new List<Vector3>(); var iB = new List<int>();
            water.Build(gAll, tAll, vAll, iAll);
            water.Build(gA, tA, vA, iA);
            water.Build(gB, tB, vB, iB);

            var uvAll = new List<Vector2>(); var cAll = new List<Color32>();
            var uvA = new List<Vector2>(); var cA = new List<Color32>();
            var uvB = new List<Vector2>(); var cB = new List<Color32>();
            Q10Water.FillAttributes(vAll, index, uvAll, cAll);
            Q10Water.FillAttributes(vA, index, uvA, cA);
            Q10Water.FillAttributes(vB, index, uvB, cB);

            var mapAll = new Dictionary<(int, int), Color32>();
            for (int i = 0; i < vAll.Count; i++)
                mapAll[(Mathf.RoundToInt(vAll[i].x * 25f), Mathf.RoundToInt(vAll[i].z * 25f))] = cAll[i];

            for (int i = 0; i < vA.Count; i++)
            {
                var key = (Mathf.RoundToInt(vA[i].x * 25f), Mathf.RoundToInt(vA[i].z * 25f));
                Assert.IsTrue(mapAll.TryGetValue(key, out var expected));
                Assert.AreEqual(expected, cA[i]);
                Assert.AreEqual(vA[i].x, uvA[i].x, 1e-4f);
                Assert.AreEqual(vA[i].z, uvA[i].y, 1e-4f);
            }
            for (int i = 0; i < vB.Count; i++)
            {
                var key = (Mathf.RoundToInt(vB[i].x * 25f), Mathf.RoundToInt(vB[i].z * 25f));
                Assert.IsTrue(mapAll.TryGetValue(key, out var expected));
                Assert.AreEqual(expected, cB[i]);
            }
        }

        [Test]
        public void NeighborTilesShareIdenticalShoreOnSeam()
        {
            // Pond clipped by the north border of the south tile and the south border of the north tile.
            var south = new KtlWater();
            south.BeginFace();
            Ring(south, 24000, 50000, 2000, 1200);
            south.EndFace();

            var north = new KtlWater();
            north.BeginFace();
            Ring(north, 24000, 0, 2000, 20);
            north.EndFace();

            var southOnly = Q10Water.BuildShoreIndex(south);
            var northOnly = Q10Water.BuildShoreIndex(north);
            var southJoined = Q10Water.BuildShoreIndexWithNeighbors(south, new[] { (north, 0, 1) });
            var northJoined = Q10Water.BuildShoreIndexWithNeighbors(north, new[] { (south, 0, -1) });

            double maxLocal = 0.0, maxJoined = 0.0;
            for (int i = 0; i <= 20; i++)
            {
                double x = -64.0 + i * 4.0; // 24000..26000 units → local -64..16
                double localDelta = Math.Abs(southOnly.ShoreDistanceM(x, 1024.0) - northOnly.ShoreDistanceM(x, -1024.0));
                double joinedDelta = Math.Abs(southJoined.ShoreDistanceM(x, 1024.0) - northJoined.ShoreDistanceM(x, -1024.0));
                if (localDelta > maxLocal) maxLocal = localDelta;
                if (joinedDelta > maxJoined) maxJoined = joinedDelta;
                Assert.LessOrEqual(joinedDelta, 0.05, $"seam x={x}: joined shore delta {joinedDelta}");
            }
            Assert.Greater(maxLocal, 0.05, "synthetic seam must reproduce a local-only mismatch");
            Assert.LessOrEqual(maxJoined, 0.05);
        }
    }
}
