using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.World;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// ADR 0321 (vqa-wave5 dk8-wasilkow-01 w01_br1_on_deck): the tertiary road w1220009817 leaves the tile on the west
    /// edge and passes under the DK8 viaduct (w145631572, bridge, 9.5 m) about 60 m inside the edge. Its closure stood
    /// at the default setback right under the deck, RoadY took the deck height and the barrier row stood on the deck
    /// along the right lane of DK8. The closure now slides towards the edge until the whole row clears the deck.
    /// </summary>
    public class WorldEdgeClosureDeckTests
    {
        static readonly System.Type Builder = System.Type.GetType("Game.World.Import.WorldEdgeBuilder, Game.World.Import.Editor", true);

        static T Call<T>(string method, params object[] args) =>
            (T)Builder.GetMethod(method, BindingFlags.Public | BindingFlags.Static).Invoke(null, args);

        [TestCase(0f)]
        [TestCase(6f)]
        public void ClosureOnRoad_BoardAndBothLensesFollowRoadSurface(float roadY)
        {
            // Synthetic flat tile, translated vertically to exercise region-local coordinates.
            var root = new GameObject("Closure test tile");
            var mesh = new Mesh();
            try
            {
                root.transform.position = Vector3.up * 20f;
                void Surface(string name, float y)
                {
                    var surface = new GameObject(name);
                    surface.transform.SetParent(root.transform, false);
                    surface.transform.localPosition = Vector3.up * (y - 0.5f);
                    surface.AddComponent<BoxCollider>().size = new Vector3(20f, 1f, 20f);
                }

                Surface("col_terrain", 0f);
                Surface("col_asphalt", roadY);
                Physics.SyncTransforms();
                object[] args = { root.transform, Vector2.zero, 0f };
                Assert.IsTrue(Call<bool>("RoadY", args));
                float y = (float)args[2];
                Assert.That(y, Is.EqualTo(roadY).Within(0.001f));

                var closure = new WorldBoundary.Closure { localPos = Vector3.up * y, widthM = 7f };
                Call<object>("BuildClosureGroupMesh", mesh, new[] { closure });
                var vertices = mesh.vertices;
                var flags = mesh.uv2;
                var uv = mesh.uv;
                var front = vertices.Where(v => Mathf.Abs(v.z + 0.75f) < 0.001f).ToArray();
                Assert.IsNotEmpty(front);
                Assert.That(front.Min(v => v.y) - roadY, Is.EqualTo(0.5f).Within(0.001f));

                var centres = vertices.Where((v, i) => flags[i].x == -8f && uv[i] == Vector2.one * 0.5f).ToArray();
                Assert.AreEqual(2, centres.Length);
                Assert.Less(centres[0].x * centres[1].x, 0f);
                foreach (var lens in centres)
                    Assert.That(lens.y - roadY, Is.EqualTo(1.14f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Dk8Wasilkow01_TertiaryUnderTheViaduct_ClosesWestOfTheDeck()
        {
            var raw = Call<List<WorldBoundary.Closure>>("PlanRegionClosures", "dk8-wasilkow-01");
            // the road crosses the west edge at n = 390 and runs east to (-936, 422); DK8 deck axis at e ~ -960
            var c = raw.Where(k => k.localPos.x > -1024f && k.localPos.x < -930f && k.localPos.z > 380f && k.localPos.z < 430f).ToList();
            Assert.AreEqual(1, c.Count, "one closure on the tertiary road west of DK8");
            float span = c[0].widthM + 5f;
            float clear = 0.5f * 9.5f + 0.5f * span + 2f;
            Assert.Less(c[0].localPos.x, -960f - clear + 1.5f, $"closure at e = {c[0].localPos.x:F1}: the row must clear the DK8 deck");
            Assert.Greater(c[0].localPos.x, -1024f + 8f * 0.9f, "still inside the tile, at least the minimum setback");
            // the barrier row stays across its own road (east-west), not along DK8
            Assert.Greater(Mathf.Abs(Mathf.Sin(c[0].headingDeg * Mathf.Deg2Rad)), 0.8f, $"closure heading {c[0].headingDeg:F0} deg = the tertiary road (east-west)");
            var resolved = Call<List<WorldBoundary.Closure>>("ResolveClosures", raw);
            Assert.AreEqual(0, Call<List<(int a, int b, float gapM)>>("FindClosureConflicts", resolved).Count);
        }
    }
}
