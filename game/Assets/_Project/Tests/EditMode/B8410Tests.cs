using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmReaderRoute;

namespace Game.Tests.EditMode
{
    // Fictional scenario, all example values WORKING_VALUE.
    public class B8410Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static string[] Required => new[] { "F1", "F2" };

        private static Reader Device(string id, params string[] formats) =>
            new Reader { Id = id, Formats = formats };

        private static Branch Site(string id = "B", long meters = 100, long travel = 8) =>
            new Branch
            {
                Id = id, DetourMeters = meters, TravelMinutes = travel,
                OpensAt = 1430, ClosesAt = 1443, ServiceMinutes = 5,
                Readers = new[] { Device("R", "F2", "F1", "F3") }
            };

        [Test]
        public void ShortestFeasibleRouteFinishesExactlyAtClosing()
        {
            var sites = new[] { Site("fast", 200, 1), Site("late", 10, 9), Site() };
            var result = Select(Load, 1430, Required, sites);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Selected, result.State);
            var route = result.Choice.Value;
            Assert.AreEqual("B", route.BranchId);
            Assert.AreEqual(100, route.DetourMeters);
            Assert.AreEqual(1438, route.Arrival);
            Assert.AreEqual(1443, route.Finish);
            Assert.AreEqual(Status.Infeasible, Select(Load, 1431, Required, new[] { Site() }).State);
        }

        [Test]
        public void CannotCombineTwoPartialReaders()
        {
            var split = Site("split", 1);
            split.Readers = new[] { Device("X", "F1"), Device("Y", "F2") };
            var result = Select(Load, 1430, Required, new[] { split });
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsFalse(result.Choice.HasValue);
            Assert.AreEqual("B", Select(Load, 1430, Required, new[] { split, Site() }).Choice.Value.BranchId);
        }

        [Test]
        public void WaitsForOpeningAndRequiresPositiveTimeInsideWindow()
        {
            var site = Site();
            var sites = new[] { site };
            var route = Select(Load, 1400, Required, sites).Choice.Value;
            Assert.AreEqual(1408, route.Arrival);
            Assert.AreEqual(1430, route.Start);
            Assert.AreEqual(1435, route.Finish);
            site.ClosesAt = 1434;
            Assert.AreEqual(Status.Infeasible, Select(Load, 1400, Required, sites).State);
            Assert.AreEqual(Status.Infeasible, Select(Load, 1426, Required, sites).State);
        }

        [Test]
        public void TiesAreOrdinalAndInputsRemainInOrder()
        {
            var upper = Site("Z");
            var readers = new[] { Device("a", "F2", "F1"), Device("Z", "F1", "F2") };
            upper.Readers = readers;
            var sites = new[] { Site("a"), upper };
            var required = Required;
            var first = Select(Load, 1430, required, sites).Choice.Value;
            Assert.AreEqual("Z", first.BranchId);
            Assert.AreEqual("Z", first.ReaderId);
            Assert.AreEqual(first, Select(Load, 1430, required, sites).Choice.Value);
            Assert.AreEqual(first, Select(Load, 1430, required, new[] { upper, sites[0] }).Choice.Value);
            Assert.AreEqual("a", sites[0].Id);
            Assert.AreEqual("a", readers[0].Id);
            Assert.AreEqual("F2", readers[0].Formats[0]);
            Assert.AreEqual("F1", required[0]);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = Select(feature, -1, null, null);
                Assert.AreEqual(feature == CargoFit.Feature.None ? CargoFit.Verdict.Incompatible :
                    CargoFit.Verdict.Unknown, result.Fit);
                Assert.AreEqual(Status.Blocked, result.State);
                Assert.IsFalse(result.Choice.HasValue);
            }
        }

        [Test]
        public void InvalidDefinitionsInvalidateEvenAnOtherwiseWinningRoute()
        {
            void Invalid(Branch other)
            {
                var result = Select(Load, 1430, Required, new[] { Site(), other });
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsFalse(result.Choice.HasValue);
            }
            Invalid(null);
            Invalid(Site());
            Invalid(Site(" "));
            Invalid(Site("N", -1));
            Invalid(Site("N", 1, -1));
            Invalid(Site("N", 1, long.MaxValue));
            Invalid(Site("N", 1, long.MaxValue - 1430));
            var site = Site("N", 10, 9);
            site.Readers = new[] { Device("R", "F1"), Device("R", "F2") };
            Invalid(site);
            site.Readers = new[] { Device("R", "F1", "F1") };
            Invalid(site);
            site.Readers = new Reader[] { null };
            Invalid(site);
            site = Site("N");
            site.OpensAt = site.ClosesAt;
            Invalid(site);
            site = Site("N");
            site.ServiceMinutes = 0;
            Invalid(site);
        }

        [Test]
        public void MissingDemandDiffersFromNoCandidates()
        {
            var sites = new Branch[0];
            Assert.AreEqual(Status.Infeasible, Select(Load, 0, Required, sites).State);
            Assert.AreEqual(Status.InvalidData, Select(Load, -1, Required, sites).State);
            Assert.AreEqual(Status.InvalidData, Select(Load, 0, Required, null).State);
            Assert.AreEqual(Status.InvalidData, Select(Load, 0, new string[0], sites).State);
            Assert.AreEqual(Status.InvalidData, Select(Load, 0, new[] { "F", "F" }, sites).State);
            Assert.AreEqual(Status.InvalidData, Select(Load, 0, new[] { " " }, sites).State);
        }
    }
}
