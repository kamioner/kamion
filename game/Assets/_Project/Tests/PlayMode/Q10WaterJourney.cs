using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TileLab;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    // Q10-05 PlayMode integration test for Q10-odbior:
    // Publishes lake (podlaskie-121-090) and river (podlaskie-092-090 / 092-091) tiles,
    // verifies Kamion/World Water shader + properties + UV0/COLOR_0 + absent unused normals,
    // compares shore mask before and after unload/reload, and asserts zero live mesh/material growth.
    public sealed class Q10WaterJourney
    {
        static string KtlPath(string id) =>
            Path.Combine(Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie", id + ".ktl");

        static (Dictionary<string, int> shoreHistogram, int meshCount, int vertexTotal, Material sampleMat) Inspect(GameObject go)
        {
            var hist = new Dictionary<string, int>();
            int meshCount = 0;
            int vertexTotal = 0;
            Material sampleMat = null;
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (!mesh || !mesh.name.StartsWith("Water_NMT", StringComparison.Ordinal)) continue;
                meshCount++;
                vertexTotal += mesh.vertexCount;

                var renderer = filter.GetComponent<MeshRenderer>();
                Assert.NotNull(renderer);
                Assert.IsTrue(renderer.enabled);
                Assert.IsNull(filter.GetComponent<Collider>(), "Water sheet must not add collision geometry");

                var mat = renderer.sharedMaterial;
                Q10Water.VerifyMaterial(mat);
                sampleMat = mat;

                var verts = mesh.vertices;
                var uvs = mesh.uv;
                var cols = mesh.colors32;
                Assert.AreEqual(verts.Length, uvs.Length, "UV0 count must match vertices");
                Assert.AreEqual(verts.Length, cols.Length, "COLOR_0 count must match vertices");
                Assert.AreEqual(0, mesh.normals.Length, "Unused normals must stay omitted to keep 0 B/v extra memory");

                int bucketZero = 0, bucketMid = 0, bucketDeep = 0;
                for (int i = 0; i < verts.Length; i++)
                {
                    Assert.AreEqual(verts[i].x, uvs[i].x, 1e-3f);
                    Assert.AreEqual(verts[i].z, uvs[i].y, 1e-3f);
                    byte r = cols[i].r;
                    if (r <= 16) bucketZero++;
                    else if (r >= 240) bucketDeep++;
                    else bucketMid++;
                    Assert.AreEqual(Q10Water.NeutralFlow, cols[i].b);
                    Assert.AreEqual(Q10Water.NeutralFlow, cols[i].a);
                }
                hist[mesh.name] = (bucketZero << 20) ^ (bucketMid << 10) ^ bucketDeep;
            }
            return (hist, meshCount, vertexTotal, sampleMat);
        }

        [UnityTest]
        public IEnumerator LakeAndRiverPublishWorldWaterAndReloadIdentically()
        {
            var tiles = new[] { "podlaskie-121-090", "podlaskie-092-090", "podlaskie-092-091" };
            bool anyFound = false;
            foreach (var id in tiles)
            {
                string path = KtlPath(id);
                if (!File.Exists(path)) continue;
                anyFound = true;
                byte[] bytes = File.ReadAllBytes(path);

                // Warm shader/resource cache before baseline resource count.
                var first = Game.World.Streaming.WorldStreamer.KtlRootFactory(id, bytes);
                var (histBefore, meshesBefore, vertsBefore, matBefore) = Inspect(first);
                Assert.Greater(meshesBefore, 0, $"{id}: expected published water meshes");
                Assert.Greater(vertsBefore, 0, $"{id}: expected water vertices");
                Assert.NotNull(matBefore);
                float rippleBefore = matBefore.GetFloat("_RippleStrength");
                float reflectBefore = matBefore.GetFloat("_Reflect");
                UnityEngine.Object.Destroy(first);
                yield return null;

                int liveMeshesBase = Resources.FindObjectsOfTypeAll<Mesh>().Length;
                int liveMatsBase = Resources.FindObjectsOfTypeAll<Material>().Length;

                // Reload and verify identical shader, parameters, shore mask histogram, and zero leak.
                var second = Game.World.Streaming.WorldStreamer.KtlRootFactory(id, bytes);
                var (histAfter, meshesAfter, vertsAfter, matAfter) = Inspect(second);
                Assert.AreEqual(meshesBefore, meshesAfter, $"{id}: mesh count mismatch after reload");
                Assert.AreEqual(vertsBefore, vertsAfter, $"{id}: vertex count mismatch after reload");
                Assert.AreEqual(rippleBefore, matAfter.GetFloat("_RippleStrength"), 1e-5f);
                Assert.AreEqual(reflectBefore, matAfter.GetFloat("_Reflect"), 1e-5f);
                Assert.AreEqual(histBefore.Count, histAfter.Count, $"{id}: shore histogram keys mismatch");
                foreach (var kv in histBefore)
                {
                    Assert.IsTrue(histAfter.TryGetValue(kv.Key, out int v), $"{id}: missing chunk {kv.Key}");
                    Assert.AreEqual(kv.Value, v, $"{id}: shore mask changed on reload for {kv.Key}");
                }
                UnityEngine.Object.Destroy(second);
                yield return null;
                yield return null;

                Assert.LessOrEqual(Resources.FindObjectsOfTypeAll<Mesh>().Length, liveMeshesBase,
                    $"{id}: live Mesh leak detected after unload");
                Assert.LessOrEqual(Resources.FindObjectsOfTypeAll<Material>().Length, liveMatsBase,
                    $"{id}: live Material leak detected after unload");
            }
            if (!anyFound) Assert.Ignore("Set KTL_INPUT to stage 3 KTL archive");
        }

        [UnityTest]
        public IEnumerator NeighborTilesShareShoreMaskOnSeam()
        {
            string southPath = KtlPath("podlaskie-092-090");
            string northPath = KtlPath("podlaskie-092-091");
            string lakePath = KtlPath("podlaskie-121-090");
            if (!File.Exists(southPath) || !File.Exists(northPath) || !File.Exists(lakePath))
                Assert.Ignore("Set KTL_INPUT to stage 3 KTL archive");

            var south = Q10Water.LoadWater(File.ReadAllBytes(southPath));
            var north = Q10Water.LoadWater(File.ReadAllBytes(northPath));
            var southIdx = Q10Water.BuildShoreIndexWithNeighbors(south, LoadPlayNeighbors("podlaskie-092-090"));
            var northIdx = Q10Water.BuildShoreIndexWithNeighbors(north, LoadPlayNeighbors("podlaskie-092-091"));
            double maxRiver = 0.0;
            int wet = 0;
            for (int e = 0; e <= 51200; e += 50)
            {
                if (south.BankFraction(e, 51200) <= 0 && north.BankFraction(e, 0) <= 0) continue;
                wet++;
                double x = e / 25.0 - 1024.0;
                maxRiver = Math.Max(maxRiver, Math.Abs(southIdx.ShoreDistanceM(x, 1024.0) - northIdx.ShoreDistanceM(x, -1024.0)));
            }
            Assert.Greater(wet, 0);
            Assert.LessOrEqual(maxRiver, 0.05, $"092-090/092-091 seam shore delta {maxRiver}");

            var lake = Q10Water.LoadWater(File.ReadAllBytes(lakePath));
            var lakeIdx = Q10Water.BuildShoreIndexWithNeighbors(lake, LoadPlayNeighbors("podlaskie-121-090"));
            Assert.Greater(lakeIdx.SegmentCount, 0);
            yield return null;
        }

        static List<(KtlWater water, int dCol, int dRow)> LoadPlayNeighbors(string id)
        {
            var list = new List<(KtlWater water, int dCol, int dRow)>();
            for (int dRow = -1; dRow <= 1; dRow++)
            for (int dCol = -1; dCol <= 1; dCol++)
            {
                if (dCol == 0 && dRow == 0) continue;
                if (!Q10Water.TryNeighborId(id, dCol, dRow, out string nid)) continue;
                string path = KtlPath(nid);
                if (!File.Exists(path)) continue;
                var water = Q10Water.LoadWater(File.ReadAllBytes(path));
                if (!water.Empty) list.Add((water, dCol, dRow));
            }
            return list;
        }
    }
}
