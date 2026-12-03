using System;
using System.Linq;
using Game.Core.Navigation;
using Game.UI.Navigation;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;

namespace NavRunner.Tests
{
    public class NavTripRepeatedTileTests
    {
        readonly ITestOutputHelper output;

        public NavTripRepeatedTileTests(ITestOutputHelper output) => this.output = output;

        [Theory]
        [InlineData("ABCB", 3, 3, 2, 180f)]
        [InlineData("ABCXB", 3, 3, 2, 180f)]
        [InlineData("ABCBX", -1, 3, 2, 180f)]
        [InlineData("ABCBXXB", 3, 3, 2, 180f)]
        [InlineData("ABXB", 1, 1, 4, 380f)]
        [InlineData("B", 1, 1, 4, 380f)]
        [InlineData("ABCBDA", 0, 0, 5, 480f)]
        public void RepeatedTileKeepsTheExpectedRouteSuffix(string visits, int current, int first, int count, float metres)
        {
            CheckSuffix("ABCBD", visits, current, first, count, metres);
        }

        [Fact]
        public void RejoiningLaterThanTheNextLegPrefersTheUpcomingOccurrence()
        {
            CheckSuffix("ABCDBE", "ABCXB", 4, 4, 2, 180f);
        }

        [Theory]
        [InlineData("ABCB", 1, 5, 480f)]
        [InlineData("ABCDB", 4, 2, 180f)]
        public void DirectTransitionPrefersTheAdjacentOccurrence(string visits, int current, int count, float metres)
        {
            CheckSuffix("ABCDBE", visits, current, current, count, metres);
        }

        [Theory]
        [InlineData(12f, 1, 4, 380f)]
        [InlineData(68f, 3, 2, 180f)]
        [InlineData(40f, 3, 2, 180f)]
        public void WhenBothNeighboursMatchTheCrossingChoosesTheOccurrence(float north, int current, int count, float metres)
        {
            // B is west of C. The route crosses B→C at north=10 and C→B at north=70.
            CheckSuffix("ABCBD", "ABCB", current, current, count, metres, new Vector2(98f, north));
        }

        void CheckSuffix(string route, string visits, int current, int first, int count, float metres,
            Vector2? positionInNewTile = null)
        {
            var tiles = route.Select(tile => tile.ToString()).ToArray();
            var data = new NavTripData
            {
                id = "repeated-tile",
                tiles = tiles,
                joins = Enumerable.Range(0, tiles.Length - 1).Select(i => new NavTripJoin
                {
                    from = tiles[i], to = tiles[i + 1], side = tiles[i][0] < tiles[i + 1][0] ? "E" : "W",
                    x = Math.Max(tiles[i][0] - 'A', tiles[i + 1][0] - 'A') * 100,
                    y = i == 1 ? 10 : i == 2 ? 70 : 0
                }).ToArray(),
                goalTile = tiles[^1],
                goalX = (tiles.Length - 1) * 100 + 80
            };
            static (bool ok, double x, double y) Anchor(string tile) => (true, (tile[0] - 'A') * 100, 0);
            var trip = new NavTrip(data, Anchor);
            Assert.False(trip.Failed, trip.FailReason);

            // Each planned leg occupies its own interval in world metres, even on a repeated tile.
            for (int i = 0; i < trip.Legs.Length; i++)
            {
                var leg = trip.Legs[i];
                float start = i * 100 - (float)leg.AnchorX;
                leg.Path = new RoutePath(2, 1);
                leg.Path.Add(new Vector2(start, 0f), 0, 50);
                leg.Path.Add(new Vector2(start + 80f, 0f), 0, 50);
                leg.Path.Destination = new Vector2(start + 80f, 0f);
                leg.Path.AddManeuver(1, Maneuver.Arrive, 0f, 0, 0);
                leg.NameMap = Array.Empty<ushort>();
                leg.Planned = true;
            }

            for (int i = 0; i < visits.Length - 1; i++) trip.SetCurrent(visits[i].ToString());
            trip.SetCurrent(visits[^1].ToString(), positionInNewTile);
            var frame = Anchor(visits[^1].ToString());
            int composed = trip.Compose(frame.x, frame.y);
            var path = trip.Combined;
            output.WriteLine($"route={route} visits={visits} current={trip.Current} legs={composed} metres={path.Length}");

            Assert.Equal(current, trip.Current);
            Assert.Equal(count, composed);
            Assert.Equal(count * 2, path.Count);
            for (int i = 0; i < count; i++)
            {
                float start = (first + i) * 100 - (float)frame.x;
                Assert.Equal(new Vector2(start, 0f), path.Points[i * 2]);
                Assert.Equal(new Vector2(start + 80f, 0f), path.Points[i * 2 + 1]);
            }
            Assert.Equal(metres, path.Length);
            Assert.Equal(trip.GoalIn(frame.x, frame.y), path.Destination);
            Assert.Equal(1, path.ManCount);
            Assert.Equal(Maneuver.Arrive, path.ManType[0]);
        }
    }
}
