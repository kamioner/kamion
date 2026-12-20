using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueSpareBoules;

namespace Game.Tests.EditMode
{
    public class B10412Tests
    {
        // WORKING_VALUE: fictional tournament, continuous minutes across midnight.
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Warehouse Depot(string id) => new Warehouse
        {
            Id = id, SpecId = "S", Stock = 3,
            Opens = 1440, Closes = 1445, IssueMinutes = 5,
            OutboundMm = 2000000, InboundMm = 3000000,
            OutboundMinutes = 8, InboundMinutes = 10
        };

        private static (CargoFit.Verdict Fit, Outcome? Status, Route Plan) Pick(
            params Warehouse[] options) => Choose(Pallets, "S", 3, 1430, 1455, options);

        [Test]
        public void ShorterRoundTripWinsDespiteLaterReturn()
        {
            var fast = Depot("fast");
            fast.OutboundMm = 1;
            fast.InboundMm = 6000000;
            fast.InboundMinutes = 4;
            var late = Depot("late");
            late.InboundMm = 1;
            late.InboundMinutes++;
            var result = Pick(fast, late, Depot("club"));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("club", result.Plan.WarehouseId);
            Assert.AreEqual(5000000L, result.Plan.DistanceMm);
            Assert.AreEqual(1438L, result.Plan.Arrival);
            Assert.AreEqual(1440L, result.Plan.IssueStart);
            Assert.AreEqual(1445L, result.Plan.IssueEnd);
            Assert.AreEqual(1455L, result.Plan.ReturnMinute);
        }

        [Test]
        public void OpensTooLateDespiteStock()
        {
            var w = Depot("A");
            w.Opens++;
            w.Closes++;
            var result = Pick(w);
            Assert.AreEqual(Outcome.Late, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void IssueMustFitOpeningWindow()
        {
            var w = Depot("A");
            w.Closes--;
            Assert.AreEqual(Outcome.Late, Pick(w).Status);
            w.OutboundMinutes = 14;
            w.IssueMinutes = 0;
            Assert.AreEqual(Outcome.Late, Pick(w).Status);
        }

        [Test]
        public void NoMatchingStock()
        {
            var other = Depot("A");
            other.SpecId = "s";
            var shortfall = Depot("B");
            shortfall.Stock--;
            var result = Pick(other, shortfall);
            Assert.AreEqual(Outcome.NoStock, result.Status);
            Assert.IsNull(result.Plan);
            Assert.AreEqual(Outcome.NoStock, Pick().Status);
        }

        [Test]
        public void TiesUseReturnThenOrdinalWithoutChangingInput()
        {
            var a = Depot("a");
            var z = Depot("Z");
            a.InboundMinutes--;
            z.InboundMinutes--;
            var options = new[] { Depot("A"), a, z };
            Assert.AreEqual("Z", Pick(options).Plan.WarehouseId);
            Assert.AreEqual("Z", Pick(options).Plan.WarehouseId);
            Assert.AreEqual("Z", Pick(z, a, options[0]).Plan.WarehouseId);
            Assert.AreEqual("A", options[0].Id);
            Assert.AreEqual("a", options[1].Id);
            Assert.AreEqual(3, z.Stock);
        }

        [Test]
        public void RejectsMalformedInputsEvenAfterValidOffer()
        {
            var w = Depot("A");
            Assert.AreEqual(Outcome.InvalidData, Pick(w, Depot("A")).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(w, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Pick(Depot(" ")).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, "S", 0, 0, 1, new[] { w }).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, "S", 1, 2, 1, new[] { w }).Status);
            w.Stock = -1;
            Assert.AreEqual(Outcome.InvalidData, Pick(w).Status);
            w.Stock = 3;
            w.Opens = w.Closes;
            Assert.AreEqual(Outcome.InvalidData, Pick(w).Status);
        }

        [Test]
        public void RejectsDistanceAndTimeOverflow()
        {
            var w = Depot("A");
            w.InboundMm = long.MaxValue;
            Assert.AreEqual(Outcome.InvalidData, Pick(w).Status);
            w.InboundMm = 1;
            w.InboundMinutes = long.MaxValue;
            var result = Pick(w);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Choose(null, null, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Status);
            Assert.IsNull(unknown.Plan);
            var missing = Choose(CargoFit.Feature.None, "S", 3, 1430, 1455, new[] { Depot("A") });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.IsNull(missing.Status);
            Assert.IsNull(missing.Plan);
        }
    }
}
