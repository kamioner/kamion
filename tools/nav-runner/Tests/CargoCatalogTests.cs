using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Game.UI.Navigation;
using UnityEngine;
using Xunit;

namespace NavRunner.Tests
{
    public class CargoCatalogTests
    {
        [Fact]
        public void Dw669RequiresSurveyEvenWithCompleteStageManifest()
        {
            string project = Path.Combine(Application.dataPath, "_Project");
            var catalog = JsonUtility.FromJson<NavTripsData>(File.ReadAllText(Path.Combine(
                project, "Gameplay/Resources/Nav/cargo_trips.authored.json")));
            var job = catalog.Find("dw669-palety");
            Assert.NotNull(job);
            Assert.Equal("Cargo24t", job.cargoPreset);
            int EmptyMass(string file)
            {
                using var data = JsonDocument.Parse(File.ReadAllText(Path.Combine(
                    project, "Vehicle/Physics/Definitions/Data", file)));
                return data.RootElement.GetProperty("massElements").EnumerateArray()
                    .Sum(element => element.GetProperty("massKg").GetInt32());
            }
            Assert.Equal(EmptyMass("tractor_4x2_generic.vehicle.json") +
                EmptyMass("curtainsider_tridem_13_6.trailer.json") + 24000, job.grossKg);

            // Manifest membership is the upper bound on installed scenes.
            using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(
                Application.dataPath, "../../Data/build_regions.d67-etap1.json")));
            var regions = manifest.RootElement.GetProperty("regions").EnumerateArray()
                .Select(region => region.GetString()).ToHashSet();
            Assert.All(catalog.requiredTiles.Concat(job.tiles), id => Assert.Contains(id, regions));
            var offers = new List<NavTripData>();
            var status = catalog.QualifyOffers(regions.Contains, true, job.tiles[0],
                job.pickupX, job.pickupY, job.cargoPreset, offers);
            if (!job.surveyAccepted)
            {
                Assert.False(catalog.DeliveryAvailable(job, job.tiles[0], regions.Contains));
                Assert.DoesNotContain(job, offers);
                return;
            }

            Assert.True(offers.Contains(job), status);
            foreach (string missing in catalog.requiredTiles)
            {
                catalog.QualifyOffers(id => id != missing && regions.Contains(id), true,
                    job.tiles[0], job.pickupX, job.pickupY, job.cargoPreset, offers);
                Assert.DoesNotContain(job, offers);
            }
        }
    }
}
