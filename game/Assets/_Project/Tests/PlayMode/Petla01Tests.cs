using System.Collections.Generic;
using Game.UI.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.PlayMode
{
    public sealed class Petla01Tests
    {
        static NavTripsData Catalog() => JsonUtility.FromJson<NavTripsData>(
            Resources.Load<TextAsset>("Nav/cargo_trips.authored").text);

        [Test]
        public void DispatchChecksSurveyTermsSeamsAndRequiredScenes()
        {
            var data = Catalog();
            var job = data.Find("dw669-palety");
            var list = new List<NavTripData>();
            bool Offered(string missing = null)
            {
                data.QualifyOffers(id => id != missing, true, job.tiles[0], job.pickupX, job.pickupY,
                    job.cargoPreset, list);
                return list.Contains(job);
            }

            // Synthetic values for qualification only.
            job.surveyAccepted = false;
            job.pickupX = job.pickupY = job.goalX = job.goalY = job.pickupRadiusM = 1;
            job.companyId = job.gateId = "test";
            job.agreedGrosz = 12345;
            job.dockX = job.dockY = job.dockWidthM = job.dockLengthM = 1;
            job.grossKg = job.maxGrossKg = 40000;
            job.dockYawMeasured = true;
            Assert.IsFalse(Offered());
            job.surveyAccepted = true;
            Assert.IsTrue(Offered());
            Assert.AreEqual(123.45m, job.AgreedPln);
            foreach (var tile in data.requiredTiles) Assert.IsFalse(Offered(tile));
            job.grossKg++;
            Assert.IsFalse(Offered());
            job.grossKg--;
            job.dockYawMeasured = false;
            Assert.IsFalse(Offered());
            job.dockYawMeasured = true;
            job.joins[0].x = 0;
            Assert.IsFalse(Offered());
        }

        [Test]
        public void StrictControlRouteCrossesThreeSeamsAndRejectsHeavierReplan()
        {
            var job = Catalog().Find("dw669-palety");
            // route_endpoints.json and region.yaml origins, independent of the unmeasured yards.
            job.goalX = 776971;
            job.goalY = 589730.175;
            job.maxGrossKg = 40000;
            var trip = new NavTrip(job, id => id switch
            {
                "dw669-bacieczki" => (true, 773899d, 594175d),
                "dw669-starosielce" => (true, 773899d, 592127d),
                "dw669-paderewskiego" => (true, 773899d, 590079d),
                "dw669-wiadukt" => (true, 775947d, 590079d),
                _ => (false, 0d, 0d)
            }, strict: true);
            trip.SetCurrent(job.tiles[0]);
            var start = new Vector2(-1024, 497.813f);
            for (int i = 0; i < job.tiles.Length; i++)
                if (trip.StepPlan(start, float.NaN)) break;
            Assert.IsFalse(trip.Failed, trip.FailReason);
            Assert.AreEqual(4, trip.Compose(773899, 594175));
            var heavier = trip.Truck;
            heavier.WeightCt++;
            trip.ReplanRemaining(heavier);
            Assert.IsTrue(trip.StepPlan(start, float.NaN));
            Assert.IsTrue(trip.Failed);
        }
    }
}
