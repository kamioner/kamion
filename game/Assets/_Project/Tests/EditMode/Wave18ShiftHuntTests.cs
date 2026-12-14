using System.Linq;
using Game.Vehicle.Physics;
using NUnit.Framework;
using Sample = Game.Vehicle.Physics.ShiftHunt.Sample;

namespace Game.Tests
{
    public sealed class Wave18ShiftHuntTests
    {
        // WORKING_VALUE: synthetic engaged gears, modes and pedal demands in trace order.
        [TestCase(false, 0.6, 1)]
        [TestCase(false, 1.0, 0)] // Kickdown
        [TestCase(true, 0.6, 0)]  // Manual downshift
        public void SameGearsDifferentRequests(bool manual, double demand, int expected)
        {
            var trace = new[]
            {
                new Sample(6, false, 0.6), new Sample(7, false, 0.6),
                new Sample(6, manual, demand), new Sample(7, false, demand)
            };
            var reports = ShiftHunt.Find(trace).ToArray();
            TestContext.WriteLine($"manual={manual} demand={demand} gears=6,7,6,7 reports={reports.Length}");
            Assert.AreEqual(expected, reports.Length);
            if (expected == 1)
                Assert.AreEqual((3, 6, 7, 6, 7), reports.Single());
        }

        [TestCase(7, false, 0.6, 1)]
        [TestCase(7, false, 1.0, 0)]
        [TestCase(7, true, 0.6, 0)]
        [TestCase(0, false, 0.6, 0)]
        public void InterveningSample(int gear, bool manual, double demand, int expected)
        {
            var trace = new[]
            {
                new Sample(6, false, 0.6), new Sample(7, false, 0.6),
                new Sample(gear, manual, demand), new Sample(7, false, 0.6),
                new Sample(6, false, 0.6), new Sample(7, false, 0.6)
            };
            Assert.AreEqual(expected, ShiftHunt.Find(trace).Count());
        }

        [Test]
        public void SlidingWindowPreservesSkippedGearsAndTraceIndex()
        {
            var trace = new[] { 4, 6, 8, 7, 7, 9, 9 }.Select(g => new Sample(g, false, 0.6)).ToArray();
            Assert.AreEqual((5, 6, 8, 7, 9), ShiftHunt.Find(trace).Single());
        }
    }
}
