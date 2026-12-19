using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrienteerDeposit;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample amounts in PLN grosze.
    public class B8014Tests
    {
        private static (string Id, string TypeId, Condition State)[] Items() =>
            new[] { ("z", "flag", Condition.Returned), ("a", "chip", Condition.Damaged),
                ("A", "flag", Condition.Missing) };

        private static (string TypeId, long? DamageGr, long? MissingGr)[] Rates() =>
            new[] { ("flag", (long?)10, (long?)400), ("chip", (long?)150, (long?)800) };

        private static void Check(long deposit, long deduction, long refund, long uncovered)
        {
            var result = Settle(Pallets | Refrigeration, "team", deposit, Items(), Rates());
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Settled, result.State);
            var value = result.Result.Value;
            Assert.AreEqual(550L, value.LossGr);
            Assert.AreEqual(deduction, value.DeductedGr);
            Assert.AreEqual(refund, value.RefundGr);
            Assert.AreEqual(uncovered, value.UncoveredGr);
        }

        [Test] public void MixedReturn() => Check(900, 550, 350, 0);
        [Test] public void AboveDeposit() => Check(500, 500, 0, 50);
        [Test] public void ExactDeposit() => Check(550, 550, 0, 0);
        [Test] public void ZeroDeposit() => Check(0, 0, 0, 550);

        private static void Reject(Status expected,
            (CargoFit.Verdict Fit, Status State, Settlement? Result) actual,
            CargoFit.Verdict fit = CargoFit.Verdict.Compatible)
        {
            Assert.AreEqual(fit, actual.Fit);
            Assert.AreEqual(expected, actual.State);
            Assert.IsFalse(actual.Result.HasValue);
        }

        [Test] public void CargoFirst()
        {
            Reject(Status.CargoRejected, Settle(null, null, -1, null, null), CargoFit.Verdict.Unknown);
            Reject(Status.CargoRejected, Settle((CargoFit.Feature)9, null, -1, null, null), CargoFit.Verdict.Unknown);
            Reject(Status.CargoRejected, Settle(None, null, -1, null, null), CargoFit.Verdict.Incompatible);
        }

        [Test] public void AbsentAndZeroRatesDiffer()
        {
            var rates = Rates();
            rates[1].DamageGr = null;
            Reject(Status.MissingTariff, Settle(Pallets, "team", 900, Items(), rates));
            Reject(Status.MissingTariff, Settle(Pallets, "team", 900, Items(), new[] { rates[0] }));
            rates[1].DamageGr = 0;
            Assert.AreEqual(500L, Settle(Pallets, "team", 900, Items(), rates).Result.Value.RefundGr);
            rates[0].MissingGr = null;
            Reject(Status.MissingTariff, Settle(Pallets, "team", 900, Items(), rates));
        }

        [Test] public void ReturnedNeedsNoRate()
        {
            var result = Settle(Pallets, "team", 900, new[] { Items()[0] },
                System.Array.Empty<(string, long?, long?)>());
            Assert.AreEqual(900L, result.Result.Value.RefundGr);
        }

        [Test] public void InvalidInput()
        {
            Reject(Status.InvalidData, Settle(Pallets, " ", 0, Items(), Rates()));
            Reject(Status.InvalidData, Settle(Pallets, "team", -1, Items(), Rates()));
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, null, Rates()));
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, Items(), null));
            var items = Items();
            items[2].Id = "z";
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, items, Rates()));
            items[2].Id = "";
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, items, Rates()));
            items[2] = ("b", null, Condition.Returned);
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, items, Rates()));
            items[2] = ("b", "flag", (Condition)99);
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, items, Rates()));
        }

        [Test] public void InvalidTariffs()
        {
            var rates = Rates();
            rates[1].TypeId = "flag";
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, Items(), rates));
            rates[1].TypeId = " ";
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, Items(), rates));
            rates[1] = ("chip", -1, 0);
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, Items(), rates));
            rates[1] = ("chip", 0, -1);
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, Items(), rates));
        }

        [Test] public void OverflowBeforeCap()
        {
            var rates = Rates();
            rates[0].MissingGr = long.MaxValue - 150;
            Assert.AreEqual(long.MaxValue, Settle(Pallets, "team", 0, Items(), rates).Result.Value.UncoveredGr);
            rates[0].MissingGr++;
            Reject(Status.InvalidData, Settle(Pallets, "team", 0, Items(), rates));
        }

        [Test] public void RepeatWithoutMutation()
        {
            var items = Items();
            var rates = Rates();
            var first = Settle(Pallets, "team", 900, items, rates);
            Assert.AreEqual(first, Settle(Pallets, "team", 900, items, rates));
            for (int i = 0; i < items.Length; i++) Assert.AreEqual(Items()[i], items[i]);
            for (int i = 0; i < rates.Length; i++) Assert.AreEqual(Rates()[i], rates[i]);
        }
    }
}
