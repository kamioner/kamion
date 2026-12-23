using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// ADR 0295 (review 2026-11-18 P1-3): authored closure setbacks (Data/Regions/&lt;id&gt;/world_edge.authored.json).
    /// Knyszyn: the closure of DK65 on the west edge stands 12 m (along the road) inside the edge instead of 49.4 m, out
    /// of the roundabout (DW671 next to it: 10 m by the default rule, its road piece is 12.6 m); the other closures keep
    /// the default, and the resolved list has no conflicts.
    /// </summary>
    public class WorldEdgeSetbackOverrideTests
    {
        [Test]
        public void Dw678ThroughRoadPairsWithBothNeighbours()
        {
            var cuts = Call<List<WorldBoundary.Closure>>("PlanRegionGraphCuts", "dw678-04");
            foreach (var neighbour in new[] { "dw678-03", "dw678-05" })
            {
                var other = Call<List<WorldBoundary.Closure>>("PlanRegionGraphCuts", neighbour);
                var shared = cuts.Where(c => c.seamKey?.StartsWith("w556063115/") == true &&
                    other.Any(o => o.seamKey == c.seamKey)).ToList();
                Assert.AreEqual(1, shared.Count, neighbour);
                Assert.AreNotEqual(shared[0].exitSide, other.Single(o => o.seamKey == shared[0].seamKey).exitSide);
            }
        }

        const string Region = "knyszyn";
        static readonly System.Type Builder = System.Type.GetType("Game.World.Import.WorldEdgeBuilder, Game.World.Import.Editor", true);

        static T Call<T>(string method, params object[] args) =>
            (T)Builder.GetMethod(method, BindingFlags.Public | BindingFlags.Static).Invoke(null, args);

        [Test]
        public void Knyszyn_WestArmsOfTheRoundabout_CloseNearTheEdge()
        {
            var raw = Call<List<WorldBoundary.Closure>>("PlanRegionClosures", Region);
            // west edge of the tile: e = -1024; DK65 leaves it at n = -533.3, DW671 at n = -642.5 (roads.graph.json)
            var west = raw.Where(c => c.localPos.x < -1024f + 61f && c.localPos.z < -480f && c.localPos.z > -700f).ToList();
            Assert.AreEqual(2, west.Count, "DK65 and DW671 leave the tile west of the roundabout");
            foreach (var c in west)
            {
                float inside = c.localPos.x + 1024f;
                Assert.That(inside, Is.InRange(8f * 0.4f, 12.5f), $"{c.road}: {inside:F1} m inside the west edge (DK65: authored 12 m along the road; DW671: 80 % of 12.6 m)");
            }
            // the closures that the file does not name keep the default rule: 60 m, or 80 % of a road shorter than that
            float def = (float)Builder.GetField("ClosureSetbackM").GetValue(null);
            Assert.AreEqual(17, raw.Count, "roads leaving the tile (roads.graph.json boundary nodes)");
            Assert.GreaterOrEqual(raw.Count(c => Mathf.Min(Mathf.Min(c.localPos.x + 1024f, 1024f - c.localPos.x), Mathf.Min(c.localPos.z + 1024f, 1024f - c.localPos.z)) > 0.5f * def), 8,
                "closures of the other long roads still stand well inside the edge");
            var resolved = Call<List<WorldBoundary.Closure>>("ResolveClosures", raw);
            Assert.AreEqual(0, Call<List<(int a, int b, float gapM)>>("FindClosureConflicts", resolved).Count);
        }

        [Test]
        public void SetbackFor_ClampsAndPicksTheNearestEntry()
        {
            var ovType = Builder.GetNestedType("SetbackOverride");
            var list = (System.Collections.IList)System.Activator.CreateInstance(typeof(List<>).MakeGenericType(ovType));
            object Ov(float e, float n, float r, float s)
            {
                object o = System.Activator.CreateInstance(ovType);
                ovType.GetField("nearEN").SetValue(o, new Vector2(e, n));
                ovType.GetField("radiusM").SetValue(o, r);
                ovType.GetField("setbackM").SetValue(o, s);
                return o;
            }
            list.Add(Ov(0f, 0f, 15f, 12f));
            list.Add(Ov(10f, 0f, 15f, 30f));
            float def = (float)Builder.GetField("ClosureSetbackM").GetValue(null);
            Assert.AreEqual(12f, Call<float>("SetbackFor", list, new Vector2(2f, 0f)));
            Assert.AreEqual(30f, Call<float>("SetbackFor", list, new Vector2(9f, 0f)));
            Assert.AreEqual(def, Call<float>("SetbackFor", list, new Vector2(100f, 0f)));
            Assert.AreEqual(def, Call<float>("SetbackFor", null, new Vector2(0f, 0f)));
        }
    }
}
