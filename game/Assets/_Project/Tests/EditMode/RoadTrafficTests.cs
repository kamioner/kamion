using System.Collections.Generic;
using Game.Core.Settings;
using Game.Gameplay.Traffic;
using Game.UI.Navigation;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>D103: the packed data gives traffic sections in Unity too (the behaviour is tested in tools/traffic-runner).</summary>
    public class RoadTrafficTests
    {
        [Test]
        public void ResourcesGiveStraightsInBothDirections()
        {
            var config = JsonUtility.FromJson<RoadTrafficConfig>(Resources.Load<TextAsset>(RoadTrafficConfig.ResourcePath).text);
            var trips = JsonUtility.FromJson<NavTripsData>(Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);
            var tiles = TileGraph.LoadDefault();
            Assert.IsTrue(config.Valid);
            Assert.AreEqual(2, config.routes.Length);
            foreach (var route in config.routes)
            {
                var plan = new RoadTrafficPlan(trips.Find(route.trip), tiles);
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
            Assert.IsTrue(JsonUtility.FromJson<PcSettingsData>("{\"schemaVersion\":1}").traffic);
            var off = PcSettingsData.Defaults(); off.traffic = false;
            Assert.IsFalse(off.SameAs(PcSettingsData.Defaults()));
            Assert.IsFalse(JsonUtility.FromJson<PcSettingsData>(JsonUtility.ToJson(off)).traffic);
        }
    }
}
