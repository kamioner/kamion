using System.Collections;
using System.Collections.Generic;
using System.IO;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using TileLab;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class Q10ForestJourney
    {
        [UnityTest]
        public IEnumerator EnterLeaveAndReturnKeepsForestIds()
        {
            var dir = System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            if (!File.Exists(Path.Combine(dir, "manifest.json"))) Assert.Ignore("KTL_INPUT required");
            foreach (string suffix in new[] { "109-078", "121-090", "109-078" })
                yield return Visit("podlaskie-" + suffix);
        }

        static IEnumerator Visit(string id)
        {
            var dir = System.Environment.GetEnvironmentVariable("KTL_INPUT") ?? @"F:\kamion-archiwum\ktl-podlasie";
            var hash = KtlCatalog.Hash(KtlCatalog.Library);
            var data = new KtlCatalog(dir).Read(id, hash, default);
            var h = KtlReader.Validate(data, 2, 1, hash);
            double x = h.EastCm / 100d, y = h.NorthCm / 100d;
            var host = new GameObject("Q10Forest turn");
            var flag = WorldStreamer.KtlOverride;
            string path = WorldStreamer.KtlRootOverride;
            List<string> first = null;
            int liveAfterFirst = -1;
            try
            {
                WorldStreamer.KtlOverride = true;
                WorldStreamer.KtlRootOverride = dir;
                var start = host.AddComponent<WorldRegionRoot>();
                start.regionId = "fixture-start";
                start.anchorX = x - 1024;
                start.anchorY = y + 1024;
                var stream = host.AddComponent<WorldStreamer>();
                stream.vehicle = host.transform;
                stream.Init(new TileGraph(new TileGraphData
                {
                    schema = TileGraph.Schema,
                    tiles = new[]
                    {
                        new TileData { id = start.regionId, xmin = x - 2048, xmax = x, ymin = y, ymax = y + 2048,
                            anchorX = x - 1024, anchorY = y + 1024,
                            neighbors = new[] { new NeighborData { id = id, side = "E", seamM = 2048 } } },
                        new TileData { id = id, xmin = x, xmax = x + 2048, ymin = y, ymax = y + 2048,
                            anchorX = x + 1024, anchorY = y + 1024,
                            neighbors = new[] { new NeighborData { id = start.regionId, side = "W", seamM = 2048 } } }
                    }
                }), 0, start);
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance;
                var type = typeof(WorldStreamer);
                type.GetField("m_NextDecide", flags).SetValue(stream, float.PositiveInfinity);
                var tile = ((System.Array)type.GetField("m_Tiles", flags).GetValue(stream)).GetValue(1);
                for (int visit = 0; visit < 3; visit++)
                {
                    stream.Policy.SetState(1, TileState.Loading);
                    type.GetMethod("BeginLoad", flags).Invoke(stream, new[] { tile });
                    float deadline = Time.realtimeSinceStartup + 60; // WORKING_VALUE
                    while (stream.StateOf(id) != TileState.Ready)
                    {
                        Assert.Less(Time.realtimeSinceStartup, deadline);
                        yield return null;
                    }
                    var root = (WorldRegionRoot)tile.GetType().GetField("root").GetValue(tile);
                    var owner = root.GetComponent("KtlRoot");
                    var rows = (List<string>)owner.GetType().GetField("Q10ForestRecords").GetValue(owner);
                    Assert.Greater(rows.Count, 0, id);
                    var keys = new HashSet<string>();
                    foreach (string row in rows) Assert.IsTrue(keys.Add(row.Split(',')[0]), row);
                    if (first == null) first = new List<string>(rows);
                    else CollectionAssert.AreEqual(first, rows, id + " visit " + visit);
                    stream.Policy.SetState(1, TileState.Unloading);
                    type.GetMethod("BeginUnload", flags).Invoke(stream, new[] { tile });
                    yield return null;
                    yield return null;
                    Assert.IsNull(stream.FrameOf(1));
                    int live = CountLive();
                    if (liveAfterFirst < 0) liveAfterFirst = live;
                    else Assert.LessOrEqual(live, liveAfterFirst, id + " live objects grew");
                }
            }
            finally
            {
                WorldStreamer.KtlOverride = flag;
                WorldStreamer.KtlRootOverride = path;
                Object.Destroy(host);
            }
            yield return null;
            yield return null;
            if (liveAfterFirst >= 0)
                Assert.LessOrEqual(CountLive(), liveAfterFirst, id + " live objects grew after destroy");
        }

        static int CountLive()
        {
            int n = 0;
            foreach (var obj in Resources.FindObjectsOfTypeAll<Texture2D>())
                if (obj && (obj.name == "Q10ForestTufts" || obj.name == "Q10ForestBark")) n++;
            return n;
        }
    }
}
