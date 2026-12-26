using System.Collections.Generic;
using Game.Core.Settings;
using Game.Gameplay.Traffic;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>D103: the packed data gives traffic sections in Unity too (the behaviour is tested in tools/traffic-runner).</summary>
    public class RoadTrafficTests
    {
        [Test]
        public void ResidentCarSurvivesActivationOfAnotherTile()
        {
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance;
            var host = new GameObject("traffic test");
            var neighbour = new GameObject("neighbour");
            var mesh = new Mesh { subMeshCount = 1 };
            WorldInstanceSet Cars(string name)
            {
                var set = ScriptableObject.CreateInstance<WorldInstanceSet>();
                set.materials = new Material[1];
                set.prototypes = new[] { new WorldInstanceSet.Prototype
                    { name = name, lods = new[] { mesh }, materialStart = new[] { 0 } } };
                return set;
            }
            var a = Cars("car_alpha");
            var b = Cars("car_beta");
            try
            {
                var root = host.AddComponent<WorldRegionRoot>();
                root.regionId = "start";
                host.AddComponent<WorldInstances>().set = a;
                var stream = host.AddComponent<WorldStreamer>();
                stream.source = new BuildTileSource(_ => false);
                stream.Init(new TileGraph(new TileGraphData
                {
                    schema = TileGraph.Schema,
                    tiles = new[]
                    {
                        new TileData { id = "start", xmin = 0, xmax = 2048, ymin = 0, ymax = 2048 },
                        new TileData { id = "other", xmin = 2048, xmax = 4096, ymin = 0, ymax = 2048 }
                    }
                }), 0, root);
                var cars = host.AddComponent<RoadTraffic>();
                var views = typeof(RoadTraffic).GetField("m_Views", Hidden);
                views.SetValue(cars, System.Array.CreateInstance(views.FieldType.GetElementType(), 0));
                var refresh = typeof(RoadTraffic).GetMethod("RefreshModels", Hidden);
                var find = typeof(RoadTraffic).GetMethod("Find", Hidden);
                refresh.Invoke(cars, new object[] { stream });
                var first = find.Invoke(cars, new object[] { "car_alpha" });
                Assert.NotNull(first);
                var other = neighbour.AddComponent<WorldRegionRoot>();
                other.regionId = "other";
                neighbour.AddComponent<WorldInstances>().set = b;
                stream.AdoptVisualQaTile(other);
                refresh.Invoke(cars, new object[] { stream });
                Assert.NotNull(find.Invoke(cars, new object[] { "car_beta" }));
                Assert.AreSame(first, find.Invoke(cars, new object[] { "car_alpha" }));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(neighbour);
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ResourcesGiveStraightsInBothDirections()
        {
            var config = JsonUtility.FromJson<RoadTrafficConfig>(Resources.Load<TextAsset>(RoadTrafficConfig.ResourcePath).text);
            var trips = Resources.Load<TextAsset>("Nav/cargo_trips.authored").text;
            var tiles = TileGraph.LoadDefault();
            Assert.IsTrue(config.Valid);
            Assert.AreEqual(2, config.routes.Length);
            foreach (var route in config.routes)
            {
                var plan = RoadTrafficPlan.FromJson(trips, route.trip, tiles);
                while (!plan.Step()) { }
                Assert.IsTrue(plan.Ok, plan.Problem);
                var sections = new List<RoadTrafficSection>();
                plan.Build(config, route, sections);
                float metres = 0f;
                foreach (var s in sections) metres += s.Length;
                Assert.Greater(metres, 2000f, route.trip);
            }
        }

        [Test]
        public void SwitchIsOnByDefault_AlsoForOlderSettingsFiles()
        {
            Assert.IsTrue(PcSettingsData.Defaults().traffic);
            Assert.IsTrue(PcSettingsJson.TryParse("{\"schemaVersion\":1}", null).traffic);
            var off = PcSettingsData.Defaults(); off.traffic = false;
            Assert.IsFalse(off.SameAs(PcSettingsData.Defaults()));
            Assert.IsFalse(PcSettingsJson.TryParse(PcSettingsJson.ToJson(off), null).traffic);
        }
    }
}
