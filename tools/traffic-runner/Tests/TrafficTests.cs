using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Gameplay.Traffic;
using Game.UI.Navigation;
using Game.World.Streaming;
using UnityEngine;
using Xunit;
using Xunit.Abstractions;
using Phase = Game.Gameplay.Traffic.RoadTrafficSim.Phase;

namespace TrafficRunner.Tests
{
    /// <summary>The committed route graphs, cut into sections exactly as the game does it.</summary>
    static class World
    {
        static string Assets => Application.dataPath + "/_Project/";
        public static readonly RoadTrafficConfig Config = JsonUtility.FromJson<RoadTrafficConfig>(
            File.ReadAllText(Assets + "Gameplay/Resources/Nav/road_traffic.authored.json"));
        public static readonly TileGraph Tiles = TileGraph.FromJson(
            File.ReadAllText(Assets + "World/Runtime/Streaming/Resources/WorldStreaming/tile_graph.json"));
        static readonly NavTripsData Trips = JsonUtility.FromJson<NavTripsData>(
            File.ReadAllText(Assets + "Gameplay/Resources/Nav/cargo_trips.authored.json"));
        public static readonly RoadTrafficSection[] Sections = Load();
        /// <summary>etap2-powrot from start to dock, junctions included: the line the simulated truck follows.</summary>
        public static RoadTrafficSection Drive { get; private set; }

        static RoadTrafficSection[] Load()
        {
            var list = new List<RoadTrafficSection>();
            foreach (var route in Config.routes)
            {
                var plan = new RoadTrafficPlan(Trips.Find(route.trip), Tiles);
                while (!plan.Step()) { }
                Assert.True(plan.Ok, route.trip + ": " + plan.Problem);
                plan.Build(Config, route, list);
                if (route.trip == "etap2-powrot") Drive = plan.WholeRoute(Config);
            }
            return list.ToArray();
        }
    }

    public class SectionTests
    {
        readonly ITestOutputHelper _out;
        public SectionTests(ITestOutputHelper o) => _out = o;

        [Fact]
        public void Config_IsValid() => Assert.True(World.Config.Valid);

        [Fact]
        public void Corridor_HasLongStraightsBothWays()
        {
            foreach (var s in World.Sections)
                _out.WriteLine($"{s.Route,-13} od {s.RouteS,6:F0} m dl. {s.Length,5:F0} m, pasy {s.Lanes.Length}, v {s.Speed.Min() * 3.6f:F0}-{s.Speed.Max() * 3.6f:F0} km/h, ({s.X[0]:F0},{s.Y[0]:F0}) -> ({s.X[^1]:F0},{s.Y[^1]:F0})");
            Assert.True(World.Sections.Where(s => s.Route == "etap2-powrot").Sum(s => s.Length) > 2000);
            Assert.True(World.Sections.Where(s => s.Route == "etap2-tam").Sum(s => s.Length) > 2000);
            Assert.All(World.Sections, s => Assert.Equal(2, s.Lanes.Length));
        }

        [Fact]
        public void ProjectAndPoint_AreInverse()
        {
            foreach (var s in World.Sections)
                for (float at = 5; at < s.Length - 5; at += 37)
                    foreach (float side in new[] { -5f, 0f, 1.75f })
                    {
                        int hint = 0;
                        s.Point(at, side, ref hint, out double x, out double y, out _, out _);
                        s.Project(x, y, out float s2, out float lat2, out _);
                        Assert.InRange(s2 - at, -0.4f, 0.4f);
                        Assert.InRange(lat2 - side, -0.1f, 0.1f);
                    }
        }
    }
}
