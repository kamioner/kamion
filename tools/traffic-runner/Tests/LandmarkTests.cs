using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Game.Core.Navigation;
using Game.Gameplay;
using Game.UI.Navigation;
using UnityEngine;
using Xunit;

namespace TrafficRunner.Tests
{
    public class LandmarkTests
    {
        static RoutePath Plan()
        {
            var job = JsonUtility.FromJson<NavTripsData>(File.ReadAllText(Application.dataPath +
                "/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json")).Find(ReturnLandmarks.Trip);
            var trip = new NavTrip(job, id =>
            {
                var t = World.Tiles.Tiles[World.Tiles.IndexOf(id)];
                return (true, t.anchorX, t.anchorY);
            });
            var start = trip.Legs[0];
            var pos = new Vector2((float)(job.startX - start.AnchorX), (float)(job.startY - start.AnchorY));
            for (int i = 0; i < trip.Legs.Length; i++) Assert.True(trip.PlanLeg(i, pos, job.startYawDeg));
            Assert.Equal(trip.Legs.Length, trip.Compose(775000, 588000));
            return trip.Combined;
        }

        static JsonElement Read(string file) => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(
            Application.dataPath + "/../../Data/Regions/dw678-01/" + file + ".json"));

        [Fact]
        public void SurveyMatchesOsmAndPackedGps()
        {
            var path = Plan();
            var roads = Read("roads.graph").GetProperty("edges").EnumerateArray().ToArray();
            JsonElement Edge(long id) => roads.Single(e => e.GetProperty("osm_way").GetInt64() == id);
            var bridge = Edge(220392586);
            var attrs = bridge.GetProperty("attrs");
            Assert.Equal("yes", attrs.GetProperty("bridge").GetProperty("v").GetString());
            Assert.Equal(1, attrs.GetProperty("layer").GetProperty("v").GetInt32());
            Assert.Equal("osm", attrs.GetProperty("bridge").GetProperty("src").GetString());
            var osm = Read("generated/streetscape_sources").GetProperty("osm");
            var wall = osm.GetProperty("ways").EnumerateArray().Single(w => w.GetProperty("osm_way").GetInt64() == 778008190);
            Assert.Equal("noise_barrier", wall.GetProperty("tags").GetProperty("wall").GetString());
            var stop = osm.GetProperty("nodes").EnumerateArray().Single(n => n.GetProperty("osm_node").GetInt64() == 5948178808);
            Assert.Equal("bus_stop", stop.GetProperty("tags").GetProperty("highway").GetString());
            Assert.Equal("Kleosin/Pętla", stop.GetProperty("tags").GetProperty("name").GetString());

            void Check(JsonElement point, float expected, float side)
            {
                double x = point[0].GetDouble(), y = point[1].GetDouble();
                var gps = new NavGuidance();
                new RouteTracker().Update(path, new Vector2((float)(x - 775000), (float)(y - 588000)), 35, 15, 0, ref gps);
                Assert.InRange(gps.RemainingM, expected - 3, expected + 3);
                World.Drive.Project(x, y, out _, out float offset, out _);
                Assert.InRange(offset, side - 1, side + 1);
            }
            Check(bridge.GetProperty("geometry")[1], 3183, -6);
            Check(wall.GetProperty("geometry").GetProperty("coordinates")[3], 3003, -18);
            Check(stop.GetProperty("geometry").GetProperty("coordinates"), 2020, 6);
            foreach (long id in new long[] { 626904183, 665616300 })
                Assert.Equal("678", Edge(id).GetProperty("attrs").GetProperty("ref").GetProperty("v").GetString());
        }

        [Theory]
        [InlineData(12)]
        [InlineData(19)]
        [InlineData(25)]
        public void ThreeHintsOnceOnActualApproach(float speed)
        {
            var path = Plan();
            var tracker = new RouteTracker();
            var hints = new ReturnLandmarks();
            int seen = 0, count = 0;
            string last = null;
            var gps = new NavGuidance();
            int i = 1;
            for (float s = path.Length - 5000; s < path.Length; s += speed * 0.1f)
            {
                while (path.S[i] < s) i++;
                var p = path.Points[i - 1]; var v = path.Points[i] - p;
                var pos = p + v * ((s - path.S[i - 1]) / v.magnitude);
                tracker.Update(path, pos, (float)(Math.Atan2(v.x, v.y) * 180 / Math.PI), speed, 0.1f, ref gps);
                var line = hints.Tick(gps, 775000d + pos.x, 588000d + pos.y, speed, false, 0.1f, ref seen);
                if (line != null && line != last)
                {
                    Assert.True(gps.NextM > 310);
                    Assert.InRange(gps.RemainingM - new[] { 3183, 3003, 2020 }[count++], 35, 156);
                }
                last = line;
            }
            Assert.Equal(3, count);
            Assert.Equal(7, seen);
        }

        [Fact]
        public void YieldBeforeAndDuringDisplayAndNeverRepeatAfterResume()
        {
            var gps = new NavGuidance { HasRoute = true, OnRoute = true, NextM = 600, RemainingM = 3300 };
            int seen = 0;
            var hints = new ReturnLandmarks();
            string Step(bool busy = false) => hints.Tick(gps, 775175, 587555, 18, busy, 0.02f, ref seen);
            Assert.Null(Step(true));
            gps.NextM = 280;
            Assert.Null(Step());
            gps.NextM = 600;
            gps.OnRoute = false;
            Assert.Null(Step());
            gps.OnRoute = true;
            Assert.Null(hints.Tick(gps, 776000, 588000, 18, false, 0.02f, ref seen));
            Assert.Equal(0, seen);
            Assert.NotNull(Step());
            Assert.Null(Step(true));
            Assert.Null(Step());
            hints = default;
            Assert.Null(Step());
            seen = 0;
            Assert.NotNull(Step());
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 6000; i++) { seen = 0; Step(); }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.Equal(0, bytes);
        }
    }
}
