using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.FerryDelay;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario inputs in simulation minutes.
    public class B2212Tests
    {
        const Feature P = Feature.Pallets;

        [TestCase(80L, 110L, 50L, 20L, Arrival.BeforeWindow)]
        [TestCase(90L, 120L, 40L, 10L, Arrival.InWindow)]
        [TestCase(129L, 159L, 1L, -29L, Arrival.InWindow)]
        [TestCase(130L, 160L, 0L, -30L, Arrival.Late)]
        [TestCase(145L, 175L, -15L, -45L, Arrival.Late)]
        public void Margin(long dock, long delivery, long margin, long change, Arrival timing)
        {
            var result = Evaluate(P, P, 100, dock, 10, 20, 120, 160);
            Assert.AreEqual(Status.Calculated, result.State);
            var f = result.Result.Value;
            Assert.AreEqual(delivery, f.DeliveryMinute);
            Assert.AreEqual(30L, f.PlannedMarginMinutes);
            Assert.AreEqual(margin, f.MarginMinutes);
            Assert.AreEqual(change, f.ChangeMinutes);
            Assert.AreEqual(timing, f.Timing);
        }

        [Test]
        public void CargoAndTimeGuards()
        {
            Reject(null, 100, 100, 10, 20, 120, 160, Status.Unknown);
            Reject(Feature.None, 100, 100, 10, 20, 120, 160, Status.Incompatible);
            Reject(P, 100, null, 10, 20, 120, 160, Status.Unknown);
            Reject(P, 100, 100, -1, 20, 120, 160, Status.InvalidRange);
            Reject(P, 100, 100, 10, 20, 160, 160, Status.InvalidRange);
            Reject(P, 100, 100, 10, 20, 161, 160, Status.InvalidRange);
            Reject(P, long.MaxValue, 100, 1, 0, 120, 160, Status.Overflow);
            Reject(P, 100, long.MaxValue - 1, 1, 1, 120, 160, Status.Overflow);
        }

        static void Reject(Feature? declared, long plan, long? dock, long exit, long drive,
            long start, long end, Status expected)
        {
            var result = Evaluate(P, declared, plan, dock, exit, drive, start, end);
            Assert.AreEqual(expected, result.State);
            Assert.IsFalse(result.Result.HasValue);
        }

        [Test]
        public void CompleteFlagsAndZeroMinutes()
        {
            const Feature both = P | Feature.Refrigeration;
            var result = Evaluate(both, both, 0, 0, 0, 0, 0, 1);
            Assert.AreEqual(Status.Calculated, result.State);
            Assert.AreEqual(1L, result.Result.Value.MarginMinutes);
            Assert.AreEqual(0L, result.Result.Value.ChangeMinutes);
        }
    }
}
