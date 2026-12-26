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
        [Theory]
        [InlineData("przejmij-zestaw", true)]
        [InlineData("etap2-powrot", true)]
        [InlineData("etap2-powrot-staly", true)]
        [InlineData("etap2-tam", false)]
        [InlineData(null, false)]
        public void DispatcherRecognizesTheSameFinalRoad(string id, bool expected) =>
            Assert.Equal(expected, ReturnLandmarks.Supports(id));

        static NavTrip Plan(string course = ReturnLandmarks.Trip)
        {
            var jobs = JsonUtility.FromJson<NavTripsData>(File.ReadAllText(Application.dataPath +
                "/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json"));
            JsonUtility.FromJson<CareerCatalog>(File.ReadAllText(Application.dataPath +
                "/_Project/Gameplay/Resources/Nav/career.authored.json")).Extend(jobs);
            var job = jobs.Find(course);
            var trip = new NavTrip(job, id =>
            {
                var t = World.Tiles.Tiles[World.Tiles.IndexOf(id)];
                return (true, t.anchorX, t.anchorY);
            }, strict: true);
            trip.Truck.WeightCt = job.grossKg / 10;
            var start = trip.Legs[0];
            var pos = new Vector2((float)(job.startX - start.AnchorX), (float)(job.startY - start.AnchorY));
            for (int i = 0; i < trip.Legs.Length; i++) Assert.True(trip.PlanLeg(i, pos, job.startYawDeg));
            Assert.Equal(trip.Legs.Length, trip.Compose(775000, 588000));
            return trip;
        }

        static JsonElement Read(string file) => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(
            Application.dataPath + "/../../Data/Regions/dw678-01/" + file + ".json"));

        [Fact]
        public void SurveyMatchesOsmAndPackedGps()
        {
            var path = Plan().Combined;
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

            void Check(double x, double y, float expected, float side)
            {
                var gps = new NavGuidance();
                new RouteTracker().Update(path, new Vector2((float)(x - 775000), (float)(y - 588000)), 35, 15, 0, ref gps);
                Assert.InRange(gps.RemainingM, expected - 3, expected + 3);
                World.Drive.Project(x, y, out _, out float offset, out _);
                Assert.InRange(offset, side - 1, side + 1);
            }
            // The point must lie on both segments, not merely be the nearest vertex of a bridge.
            var deck = bridge.GetProperty("geometry");
            var road = Edge(626904183).GetProperty("geometry");
            foreach (var segment in new[] { (deck[1], deck[2]), (road[3], road[4]) })
            {
                var (a, b) = segment;
                double x = a[0].GetDouble(), y = a[1].GetDouble();
                double t = (775239.534 - x) / (b[0].GetDouble() - x);
                Assert.InRange(t, 0, 1);
                Assert.InRange(y + t * (b[1].GetDouble() - y), 587645.23, 587645.25);
            }
            Check(775239.534, 587645.239, 3187, 0);
            var barrier = wall.GetProperty("geometry").GetProperty("coordinates")[3];
            Check(barrier[0].GetDouble(), barrier[1].GetDouble(), 3003, -18);
            var platform = stop.GetProperty("geometry").GetProperty("coordinates");
            Check(platform[0].GetDouble(), platform[1].GetDouble(), 2020, 6);
            var props = Read("generated/streetscape_qa").GetProperty("furniture");
            Assert.True(props.GetProperty("noise_barriers").GetProperty("style_rule_m")
                .GetProperty("override:dw678-01-kleosin-west-noise-screen").GetInt32() > 0);
            Assert.True(props.GetProperty("points").GetProperty("bus_stop").GetInt32() > 0);
            foreach (long id in new long[] { 626904183, 665616300 })
                Assert.Equal("678", Edge(id).GetProperty("attrs").GetProperty("ref").GetProperty("v").GetString());
        }

        [Theory]
        [InlineData(12, "przejmij-zestaw")]
        [InlineData(19, "przejmij-zestaw")]
        [InlineData(25, "przejmij-zestaw")]
        [InlineData(12, "etap2-powrot")]
        [InlineData(19, "etap2-powrot")]
        [InlineData(25, "etap2-powrot")]
        [InlineData(19, "etap2-powrot-staly")]
        public void ThreeHintsOnceOnActualApproach(float speed, string course)
        {
            var trip = Plan(course);
            var path = trip.Combined;
            var voice = new NavVoiceDriver();
            var queue = new NavVoiceQueue();
            float busySeconds = 0;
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
                // Use the actual GPS triggers. Allow 5 s for each spoken announcement (no audio bank offline).
                if (voice.Update(trip.NamesGraph, path, ref gps, speed, queue) > 0) busySeconds = 5;
                while (queue.TryDequeue(out _)) { }
                var line = hints.Tick(gps, 775000d + pos.x, 588000d + pos.y, speed, busySeconds > 0, 0.1f, ref seen);
                if (busySeconds > 0 || gps.Stage != TurnStage.Preview) Assert.Null(line);
                busySeconds -= 0.1f;
                if (line != null && line != last)
                {
                    Assert.True(gps.NextM > 310);
                    if (count == 0) Assert.Equal("Zwolnij przed łukiem pod wiaduktem.", line);
                    if (count == 1)
                    {
                        Assert.Equal(Maneuver.Roundabout, path.ManType[gps.Next]);
                        Assert.Equal(2, gps.NextExit);
                        Assert.InRange(gps.RemainingM - gps.NextM, 2676, 2682);
                        Assert.Equal("Za ekranami wybierz 2. zjazd z ronda.", line);
                    }
                    if (count == 2)
                    {
                        Assert.Equal(Maneuver.SlightRight, path.ManType[gps.Next]);
                        Assert.InRange(gps.RemainingM - gps.NextM, 952, 958);
                        Assert.Equal("Za przystankiem jedź 1 km prosto.", line);
                    }
                    Assert.InRange(gps.RemainingM - new[] { 3187, 3003, 2020 }[count++], 35, 166);
                }
                last = line;
            }
            Assert.Equal(3, count);
            Assert.Equal(7, seen);
        }

        [Fact]
        public void ChangedExitOrEarlierTurnCancelsTheAdvice()
        {
            var hints = new ReturnLandmarks();
            int seen = 0;
            var gps = new NavGuidance { HasRoute = true, OnRoute = true, NextM = 424, NextExit = 1, RemainingM = 3103 };
            string Barrier() => hints.Tick(gps, 775277, 587720, 15, false, 0.02f, ref seen);
            Assert.Null(Barrier());
            Assert.Equal(0, seen);
            gps.NextExit = 2;
            Assert.NotNull(Barrier());
            gps.NextExit = 3;
            Assert.Null(Barrier());
            gps.RemainingM = 2120;
            gps.NextExit = 0;
            gps.NextM = 1050;
            Assert.Null(hints.Tick(gps, 775540, 588640, 15, false, 0.02f, ref seen));
            Assert.Equal(2, seen);
        }

        [Fact]
        public void YieldBeforeAndDuringDisplayAndNeverRepeatAfterResume()
        {
            var gps = new NavGuidance { HasRoute = true, OnRoute = true, NextM = 600, RemainingM = 3300 };
            int seen = 0;
            var hints = new ReturnLandmarks();
            string Step(bool busy = false) => hints.Tick(gps, 775175, 587555, 18, busy, 0.02f, ref seen);
            Assert.Null(Step(true));
            gps.Stage = TurnStage.Prepare;
            Assert.Null(Step());
            gps.Stage = TurnStage.Execute;
            Assert.Null(Step());
            gps.Stage = TurnStage.Preview;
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
