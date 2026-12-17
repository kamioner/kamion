using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.QuarryIntake;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times, masses and rates are synthetic.
    public class B2511Tests
    {
        private static Result Forecast(CargoFit.Feature? declared, int load = 55, int close = 111)
        {
            return QuarryIntake.Check(declared, 100, 10, 5, 100, 110, 110, close, load,
                new[] { new Delivery("b", 110, 20), new Delivery("past", 99, 100),
                    new Delivery("mid", 105, 40), new Delivery("B", 110, 10),
                    new Delivery("future", 111, 100) });
        }

        [Test]
        public void EmptyTimeDoesNotConsumeLaterDeliveries()
        {
            var r = Forecast(CargoFit.Feature.LooseBulk);
            Assert.AreEqual(Status.Success, r.State);
            Assert.AreEqual(55, r.FreeKg);
            Assert.AreEqual(0L, r.OverflowKg);
            Assert.IsNull(r.OverflowMinute);
        }

        [Test]
        public void RequiresExplicitBulkCapability()
        {
            Assert.AreEqual(Status.Unknown, Forecast(null).State);
            Assert.AreEqual(Status.Incompatible, Forecast(CargoFit.Feature.None).State);
            Assert.IsNull(Forecast(null).FreeKg);
            Assert.IsNull(Forecast(CargoFit.Feature.None).FreeKg);
        }

        [Test]
        public void InvalidInputDiffersFromClosedWindow()
        {
            const CargoFit.Feature bulk = CargoFit.Feature.LooseBulk;
            Assert.AreEqual(Status.InvalidInput, Forecast(bulk, 0).State);
            Assert.AreEqual(Status.InvalidInput, Forecast(bulk, 55, 110).State);
            Assert.AreEqual(Status.InvalidInput, QuarryIntake.Check(bulk, 10, 0, 0, 0, 1, 0, 2, 1,
                new[] { new Delivery("a", 0, 1), new Delivery("a", 1, 1) }).State);
            Assert.AreEqual(Status.NoSolution, QuarryIntake.Check(bulk, 10, 0, 0, 0, 1, 0, 1, 1,
                new Delivery[0]).State);
        }

        [Test]
        public void OwnLoadFollowsAllScheduledLoads()
        {
            var r = Forecast(CargoFit.Feature.LooseBulk, 56);
            Assert.AreEqual(Status.NoSolution, r.State);
            Assert.AreEqual(55, r.FreeKg);
            Assert.AreEqual(1L, r.OverflowKg);
            Assert.AreEqual(110, r.OverflowMinute);
        }

        [Test]
        public void EarlierOverflowIncludesWholeGroupEvenIfLaterConsumptionWouldHideIt()
        {
            var r = QuarryIntake.Check(CargoFit.Feature.LooseBulk, 100, 10, 100, 0, 2, 0, 3, 1,
                new[] { new Delivery("z", 0, int.MaxValue), new Delivery("a", 0, int.MaxValue) });
            Assert.AreEqual(Status.NoSolution, r.State);
            Assert.IsNull(r.FreeKg);
            Assert.AreEqual(4294967204L, r.OverflowKg);
            Assert.AreEqual(0, r.OverflowMinute);
        }

        [Test]
        public void ConsumptionUsesWideProduct()
        {
            var r = QuarryIntake.Check(CargoFit.Feature.LooseBulk, 100, 100, int.MaxValue,
                0, 2, 0, 3, 100, new Delivery[0]);
            Assert.AreEqual(Status.Success, r.State);
            Assert.AreEqual(100, r.FreeKg);
        }
    }
}
