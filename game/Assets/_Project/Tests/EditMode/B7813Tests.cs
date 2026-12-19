using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfDamage;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic panel, defects and prices in grosze.
    public class B7813Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Protocol Panel(params Defect[] defects) => new Protocol("P", defects);
        private static readonly Rate[] Rates = { new Rate("chip", 80), new Rate("cut", 50) };

        [Test]
        public void ChargesOnlyNewIdsAndPreservesInputs()
        {
            var defects = new[] { new Defect("a", "cut"), new Defect("old", "chip"), new Defect("Z", "chip") };
            var issued = Panel(new Defect("old", "cut"), new Defect("gone", "unknown"));
            var returned = Panel(defects);
            for (int i = 0; i < 2; i++)
            {
                var check = Evaluate(Pallets | CargoFit.Feature.Refrigeration, issued, returned, Rates, 200);
                Assert.AreEqual(CargoFit.Verdict.Compatible, check.Verdict);
                Assert.AreEqual(Status.Priced, check.Result.State);
                Assert.AreEqual(130L, check.Result.ChargeGrosze);
                Assert.AreEqual(2, check.Result.NewIds.Count);
                Assert.AreEqual("Z", check.Result.NewIds[0]);
                Assert.AreEqual("a", check.Result.NewIds[1]);
                Assert.AreEqual("a", defects[0].Id);
                Assert.AreEqual("old", issued.Defects[0].Id);
                Assert.AreEqual("chip", Rates[0].Type);
            }
        }

        [Test]
        public void RemovedAndExistingDefectsNeedNoRates()
        {
            var old = new Defect("A", "unknown");
            var result = Evaluate(Pallets, Panel(old, new Defect("B", "cut")), Panel(old), new Rate[0], 10).Result;
            Assert.AreEqual(0L, result.ChargeGrosze);
            Assert.AreEqual(0, result.NewIds.Count);
        }

        [Test]
        public void MissingEitherProtocolPreventsPricing()
        {
            foreach (var result in new[] { Evaluate(Pallets, null, Panel(), Rates, 0).Result,
                                           Evaluate(Pallets, Panel(), null, Rates, 0).Result })
            {
                Assert.AreEqual(Status.MissingProtocol, result.State);
                Assert.IsNull(result.ChargeGrosze);
            }
        }

        [Test]
        public void MissingRatePreventsPartialChargeEvenAtCap()
        {
            var result = Evaluate(Pallets, Panel(), Panel(new Defect("A", "cut"), new Defect("B", "Cut")), Rates, 50).Result;
            Assert.AreEqual(Status.MissingRate, result.State);
            Assert.IsNull(result.ChargeGrosze);
        }

        [Test]
        public void CapBoundsEvenOverflowingTotal()
        {
            var returned = Panel(new Defect("a", "cut"), new Defect("A", "cut"));
            foreach (long limit in new[] { 0L, 99L, 100L, 101L })
                Assert.AreEqual(System.Math.Min(limit, 100L), Evaluate(Pallets, Panel(), returned, Rates, limit).Result.ChargeGrosze);
            var extreme = new[] { new Rate("cut", long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, Panel(), returned, extreme, long.MaxValue).Result.ChargeGrosze);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var check = Evaluate(feature, null, null, null, -1);
                var unknown = feature == null || feature == (CargoFit.Feature)8;
                Assert.AreEqual(unknown ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, check.Verdict);
                Assert.IsNull(check.Result);
            }
        }

        [Test]
        public void InvalidDefinitionsNeverProduceCharge()
        {
            var d = new Defect("A", "cut");
            var duplicate = Panel(d, d);
            Invalid(duplicate, Panel(), Rates, 0);
            Invalid(Panel(), duplicate, Rates, 0);
            Invalid(Panel(), new Protocol("p", new Defect[0]), Rates, 0);
            Invalid(new Protocol("", new Defect[0]), new Protocol("", new Defect[0]), Rates, 0);
            Invalid(Panel(), new Protocol("P", null), Rates, 0);
            Invalid(Panel(new Defect(null, "cut")), Panel(), Rates, 0);
            Invalid(Panel(), Panel(new Defect("A", " ")), Rates, 0);
            Invalid(Panel(), Panel(), null, 0);
            Invalid(Panel(), Panel(), new[] { Rates[0], Rates[0] }, 0);
            Invalid(Panel(), Panel(), new[] { new Rate(" ", 0) }, 0);
            Invalid(Panel(), Panel(), new[] { new Rate("cut", -1) }, 0);
            Invalid(Panel(), Panel(), Rates, -1);
        }

        private static void Invalid(Protocol issued, Protocol returned, Rate[] rates, long limit)
        {
            var result = Evaluate(Pallets, issued, returned, rates, limit).Result;
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.ChargeGrosze);
        }
    }
}
