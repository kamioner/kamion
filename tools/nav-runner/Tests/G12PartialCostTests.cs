using System.Linq;
using Game.Core.Navigation;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    public class G12PartialCostTests
    {
        // A--B--C. The A-C bypass continues straight at both junctions (no turn costs).
        static RouteGraph Build(bool geometry)
        {
            var a = Vector2.zero;
            var b = new Vector2(100, 0);
            var c = new Vector2(200, 0);
            var g = new RouteGraph
            {
                NodePos = new[] { a, b, c }, NodeFlags = new byte[3],
                EdgeFrom = new[] { 0, 1, 0 }, EdgeTo = new[] { 1, 2, 2 },
                EdgeStart = new[] { 0, 2, 4, 10 },
                Points = new[] { a, b, b, c, a, new Vector2(-20, 0), new Vector2(-20, 50),
                    new Vector2(220, 50), new Vector2(220, 0), c },
                EdgeLength = new[] { 2000f, 500f, 380f },
                EdgeClass = new byte[] { 1, 1, 1 }, EdgeFlags = new byte[3],
                EdgeName = new ushort[3], Names = new[] { "" },
                EdgeMaxSpeed = new byte[3], EdgeMaxSpeedOsm = new bool[3],
                EdgeMaxWeightC = new ushort[3], EdgeMaxAxleLoadC = new ushort[3],
                EdgeMaxHeightCm = new ushort[3], EdgeMaxLengthCm = new ushort[3]
            };
            g.BuildAdjacency();
            if (geometry)
            {
                for (int e = 0; e < g.EdgeCount; e++) g.EdgeLength[e] = g.GeomLength(e);
                g.BuildAdjacency();
            }
            return g;
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void PartialWeightsChangeTheWinningRoute(bool reverse, bool sameEdge)
        {
            var start = new Vector2(sameEdge ? 10 : 30, 0);
            var goal = new Vector2(sameEdge ? 90 : 160, 0);
            if (reverse) (start, goal) = (goal, start);

            // Direct costs 1600 or 1700 weighted metres. Only the partial lengths differ.
            float bypass = sameEdge ? 0.1f * 2000 + 380 + 500 + 0.1f * 2000
                                    : 0.3f * 2000 + 380 + 0.4f * 500;
            Check(Build(false), sameEdge ? new[] { 1, 4, 3, 1 } : new[] { 1, 4, 3 },
                bypass, sameEdge ? 500 : 450);
            float direct = sameEdge ? 80 : 130;
            Check(Build(true), sameEdge ? new[] { 0 } : new[] { 0, 2 }, direct, direct);

            void Check(RouteGraph graph, int[] edges, float metres, float distance)
            {
                var path = RoutePath.For(graph);
                Assert.Equal(PlanStatus.Ok, new RoutePlanner(graph).Plan(start, float.NaN, goal, path));
                var expected = reverse ? edges.Reverse().Select(d => d ^ 1) : edges.AsEnumerable();
                Assert.Equal(expected, path.Directed.Take(path.DirectedCount));
                Assert.Equal(metres / (30f / 3.6f), path.CostSeconds, 3);
                Assert.Equal(distance, path.Length, 3);
            }
        }
    }
}
