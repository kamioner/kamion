using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraEncore;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B4512Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(1420, 1440, 1460, 20, 40)]
        [TestCase(1450, 1450, 1460, 0, 10)]
        [TestCase(1460, 1460, 1460, 0, 0)]
        [TestCase(1470, 1470, 1470, 0, 0)]
        public void ArrivalCanAbsorbEncore(int arrival, int pickup, int encorePickup,
            int wait, int encoreWait)
        {
            var encore = new Ending("bis", 1450);
            var result = Compare(Pallets | CargoFit.Feature.LooseBulk, encore,
                new Ending("base", 1430), 10, arrival, 15, 1474);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plans = result.Plans.Value;
            Assert.AreEqual("base", plans.Earlier.Concert.Id);
            Assert.AreEqual("bis", plans.Later.Concert.Id);
            Assert.AreEqual(pickup, plans.Earlier.PickupMinute);
            Assert.AreEqual(encorePickup, plans.Later.PickupMinute);
            Assert.AreEqual(pickup + 15, plans.Earlier.LoadedMinute);
            Assert.AreEqual(encorePickup + 15, plans.Later.LoadedMinute);
            Assert.AreEqual(1459 - pickup, plans.Earlier.ReserveMinutes);
            Assert.AreEqual(1459 - encorePickup, plans.Later.ReserveMinutes);
            Assert.AreEqual(wait, plans.Earlier.WaitMinutes);
            Assert.AreEqual(encoreWait, plans.Later.WaitMinutes);
            Assert.AreEqual(encoreWait - wait, plans.ExtraWaitMinutes);
            Assert.IsFalse(plans.Later.Fits);
            Assert.AreEqual(1450, encore.EndMinute);
        }

        [Test]
        public void OrdinalTieAndExactClosingAtLimit()
        {
            var plans = Compare(Pallets, new Ending("a", long.MaxValue),
                new Ending("Z", long.MaxValue), 0, 0, 0, long.MaxValue).Plans.Value;
            Assert.AreEqual("Z", plans.Earlier.Concert.Id);
            Assert.AreEqual(long.MaxValue, plans.Later.WaitMinutes);
            Assert.AreEqual(0, plans.Later.ReserveMinutes);
            Assert.IsTrue(plans.Later.Fits);
            Assert.AreEqual(0, plans.ExtraWaitMinutes);
        }

        [Test]
        public void CargoVerdictPrecedesArithmetic()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        private static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = Compare(declared, new Ending("A", 0), new Ending("B", long.MaxValue),
                1, 0, 1, 0);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Plans.HasValue);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("A")]
        public void InvalidId(string id)
        {
            Assert.Throws<ArgumentException>(() =>
                Compare(Pallets, new Ending("A", 0), new Ending(id, 1), 0, 0, 0, 0));
        }

        [TestCase(-1, 0, 0, 0, 0)]
        [TestCase(0, -1, 0, 0, 0)]
        [TestCase(0, 0, -1, 0, 0)]
        [TestCase(0, 0, 0, -1, 0)]
        [TestCase(0, 0, 0, 0, -1)]
        public void NegativeMinute(int end, int packing, int arrival, int loading, int closing)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Compare(Pallets, new Ending("A", end), new Ending("B", 1),
                    packing, arrival, loading, closing));
        }

        [TestCase(1, 0)]
        [TestCase(0, 1)]
        public void OverflowIsInvalid(int packing, int loading)
        {
            Assert.Throws<OverflowException>(() => Compare(Pallets, new Ending("A", 0),
                new Ending("B", long.MaxValue), packing, 0, loading, 0));
        }
    }
}
