using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DairySwap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes and equipment.
    public class B2611Tests
    {
        const CargoFit.Feature Full = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        static readonly Shop A = new Shop("A", 110, 200, 5, 2, 20);
        static readonly Shop B = new Shop("B", 100, 115, 4, 5, 1);

        [Test]
        public void LaterReturnAvoidsLateDelivery()
        {
            var result = Compare(100, A, B, 3, 10, Full);
            Assert.AreEqual(Outcome.Success, result.Status);
            var best = result.Best.Value;
            var other = result.Alternative.Value;
            Assert.AreEqual(("B", "A", 109L, 124L, 0L, 144L),
                (best.First, best.Second, best.FirstFinish, best.SecondFinish, best.TotalLate, best.ReturnAt));
            Assert.AreEqual(("A", "B", 115L, 122L, 8L, 123L),
                (other.First, other.Second, other.FirstFinish, other.SecondFinish, other.TotalLate, other.ReturnAt));
        }

        [Test]
        public void EquipmentGatesCalculation()
        {
            var unknown = Compare(100, A, B, 3, 10, null);
            var missing = Compare(100, A, B, 3, 10, CargoFit.Feature.Pallets);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(Outcome.Incompatible, missing.Status);
            Assert.IsTrue(unknown.Best == null && unknown.Alternative == null);
            Assert.IsTrue(missing.Best == null && missing.Alternative == null);
        }

        [Test]
        public void ExclusiveClosingAndBothTieBreakers()
        {
            var lower = new Shop("a", 0, 5, 0, 0, 0);
            var upper = new Shop("Z", 0, 5, 0, 0, 0);
            var tie = Compare(5, lower, upper, 0, 0, Full).Best.Value;
            Assert.AreEqual(2L, tie.TotalLate);
            Assert.AreEqual("Z", tie.First);
            var faster = Compare(0, lower, upper, 2, 4, Full);
            Assert.AreEqual(0L, faster.Alternative.Value.TotalLate);
            Assert.AreEqual("a", faster.Best.Value.First);
            Assert.AreEqual(2L, faster.Best.Value.ReturnAt);
        }

        [Test]
        public void InvalidRangesAndOverflow()
        {
            Assert.AreEqual(Outcome.InvalidInput, Compare(0, A, A, 0, 0, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Compare(0, A, B, 0, -1, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Compare(0, A, new Shop("X", 2, 2, 1, 0, 0), 0, 0, Full).Status);
            Assert.AreEqual(Outcome.InvalidInput, Compare(long.MaxValue, A, B, 0, 0, Full).Status);
            var x = new Shop("X", 0, 1, 0, 0, 0);
            var y = new Shop("Y", 0, 1, 0, 0, 0);
            Assert.AreEqual(Outcome.InvalidInput, Compare(long.MaxValue, x, y, 0, 0, Full).Status);
        }
    }
}
