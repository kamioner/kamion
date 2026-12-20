using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomDeposit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample IDs, minutes and PLN grosze.
    public class B5314Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Rate[] Prices = { new Rate(1440, 1500, 250), new Rate(0, 1440, 101) };

        static Movement Issue(long minute, string rack = "R", string shop = "A") =>
            new Movement(minute, ActionKind.Issue, rack, shop);

        static Movement Back(long minute, string rack = "R", string shop = "A") =>
            new Movement(minute, ActionKind.Return, rack, shop);

        static void Reject(Status expected, Rate[] prices, params Movement[] moves)
        {
            var outcome = Calculate(Pallets, prices, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Fit);
            Assert.AreEqual(expected, outcome.State);
            Assert.IsNull(outcome.Result);
        }

        [Test]
        public void ReissueAtMidnightUsesNewRateOnlyForNewHolder()
        {
            var moves = new[] { Issue(0, "r", "a"), Issue(1439), Back(1440), Issue(1440, "R", "a"),
                Issue(1499, "Z") };
            for (int i = 0; i < 2; i++)
            {
                var outcome = Calculate(Pallets | CargoFit.Feature.Refrigeration, Prices, moves);
                Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Fit);
                Assert.AreEqual(Status.Success, outcome.State);
                var report = outcome.Result;
                Assert.AreEqual("A,a", string.Join(",", report.GroszeByWorkshop.Keys));
                Assert.AreEqual((101L, 250L), report.GroszeByWorkshop["A"]);
                Assert.AreEqual((0L, 351L), report.GroszeByWorkshop["a"]);
                Assert.AreEqual("R,Z,r", string.Join(",", report.OpenByRack.Keys));
                Assert.AreEqual(("a", 250L), report.OpenByRack["R"]);
                Assert.AreEqual(("a", 101L), report.OpenByRack["r"]);
                Assert.AreEqual(("A", 250L), report.OpenByRack["Z"]);
                Assert.AreEqual(1440L, Prices[0].FromMinute);
                Assert.AreEqual(ActionKind.Return, moves[2].Kind);
            }
        }

        [Test]
        public void ReturnAfterExpiryAndRepeatedCycle()
        {
            var report = Calculate(Pallets, Prices, new[] {
                Issue(0), Back(1440), Issue(1440), Back(1500) }).Result;
            Assert.AreEqual(0, report.OpenByRack.Count);
            Assert.AreEqual((351L, 0L), report.GroszeByWorkshop["A"]);
        }

        [Test]
        public void EmptyLedger()
        {
            var report = Calculate(Pallets, new Rate[0], new Movement[0]).Result;
            Assert.AreEqual(0, report.OpenByRack.Count);
            Assert.AreEqual(0, report.GroszeByWorkshop.Count);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)128,
                CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var outcome = Calculate(feature, null, null);
                var expected = feature == null || feature == (CargoFit.Feature)128
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible;
                Assert.AreEqual(expected, outcome.Fit);
                Assert.AreEqual(Status.Blocked, outcome.State);
                Assert.IsNull(outcome.Result);
            }
        }

        [Test]
        public void RejectImpossibleMovements()
        {
            Reject(Status.Infeasible, Prices, Issue(0), Back(1), Back(1));
            Reject(Status.Infeasible, Prices, Back(0), Issue(0));
            Reject(Status.Infeasible, Prices, Issue(0), Issue(1, "R", "B"));
            Reject(Status.Infeasible, Prices, Issue(0), Back(1, "R", "a"));
            Reject(Status.Infeasible, Prices, Issue(0), Back(1, "r"));
            Reject(Status.Infeasible, Prices, Issue(1500));
            Reject(Status.Infeasible, new[] { new Rate(1, 2, 1) }, Issue(0));
        }

        [Test]
        public void InvalidDefinitions()
        {
            Reject(Status.InvalidData, null);
            Reject(Status.InvalidData, Prices, null);
            foreach (var bad in new[] { new Rate(-1, 0, 1), new Rate(2, 2, 1), new Rate(3, 2, 1),
                new Rate(0, 1, 0), new Rate(0, 1, -1) })
                Reject(Status.InvalidData, new[] { bad });
            Reject(Status.InvalidData, new[] { Prices[0], Prices[0] });
            Reject(Status.InvalidData, new[] { Prices[1], new Rate(1439, 1441, 1) });
        }

        [Test]
        public void InvalidMovements()
        {
            Reject(Status.InvalidData, Prices, Issue(-1));
            Reject(Status.InvalidData, Prices, Issue(1440), Back(1));
            Reject(Status.InvalidData, Prices, Issue(0, null));
            Reject(Status.InvalidData, Prices, Issue(0, "R", " "));
            Reject(Status.InvalidData, Prices, Issue(0, " R"));
            Reject(Status.InvalidData, Prices, new Movement(0, (ActionKind)99, "R", "A"));
        }

        [Test]
        public void CheckBothSumsIndependently()
        {
            var rates = new[] { new Rate(0, 1, long.MaxValue), new Rate(1, 2, 1) };
            var report = Calculate(Pallets, rates, new[] { Issue(0), Back(1), Issue(1) }).Result;
            Assert.AreEqual((long.MaxValue, 1L), report.GroszeByWorkshop["A"]);
            Reject(Status.InvalidData, rates, Issue(0), Issue(1, "S"));
            Reject(Status.InvalidData, rates, Issue(0), Back(1), Issue(1), Back(2));
        }
    }
}
