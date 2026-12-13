using System;
using System.IO;
using Game.Vehicle.Physics;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Regression065Tests
    {
        const string Neutral = "amt12_od_class";

        static bool ContainsRetiredName(string value) =>
            value?.IndexOf("traxon", StringComparison.OrdinalIgnoreCase) >= 0;

        static string FindViolation(string path, string json)
        {
            if (ContainsRetiredName(Path.GetFileName(path))) return path;

            // All definition types share id. Tractor and trailer also share axles.
            var data = JsonUtility.FromJson<VehicleDefinition>(json);
            if (ContainsRetiredName(data.id) || ContainsRetiredName(data.engineId) ||
                ContainsRetiredName(data.gearboxId)) return path;
            if (data.axles != null)
                foreach (var axle in data.axles)
                    if (ContainsRetiredName(axle.tireId)) return path;
            return null;
        }

        [Test]
        public void VehicleDefinitionNamesAndIdsAreNeutral()
        {
            var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "_Project/Vehicle/Physics/Definitions/Data"));
            var files = Directory.GetFiles(directory, "*.json", SearchOption.AllDirectories);
            var gearbox = Path.Combine(directory, Neutral + ".gearbox.json");
            CollectionAssert.Contains(files, gearbox);
            foreach (var path in files)
            {
                var json = File.ReadAllText(path);
                Assert.That(FindViolation(path, json), Is.Null, path);
                if (path == gearbox)
                    Assert.That(JsonUtility.FromJson<GearboxDefinition>(json).id, Is.EqualTo(Neutral), path);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RetiredNameReportsOffendingPath(bool uppercase)
        {
            const string retired = "amt12_od_traxon_class";
            string bad = uppercase ? retired.ToUpperInvariant() : retired;
            string badPath = $"fixture/{bad}.gearbox.json";
            string goodPath = $"fixture/{Neutral}.gearbox.json";
            const string tractor = "fixture/tractor.vehicle.json";

            Assert.That(FindViolation(badPath, $"{{\"id\":\"{Neutral}\"}}"), Is.EqualTo(badPath));
            Assert.That(FindViolation(goodPath, $"{{\"id\":\"{bad}\"}}"), Is.EqualTo(goodPath));
            Assert.That(FindViolation(tractor, $"{{\"gearboxId\":\"{bad}\"}}"), Is.EqualTo(tractor));
        }
    }
}
