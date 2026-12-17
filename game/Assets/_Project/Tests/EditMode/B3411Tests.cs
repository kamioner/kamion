using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritDropOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional scenarios in kg and simulation minutes.
    public class B3411Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static readonly Drop Near = new Drop("A", 40, 0, 60, 5, 2);
        private static readonly Drop Far = new Drop("B", 60, 0, 60, 4, 8);

        private static void Expect(Outcome expected, Drop a, Drop b, int stock = 100,
            int departure = 0, int ab = 2, int ba = 3, CargoFit.Feature? declared = Bulk)
        {
            var result = Plan(declared, stock, departure, a, b, ab, ba);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.First.HasValue);
            Assert.IsFalse(result.Second.HasValue);
        }

        private static void CheckUnload(Unload? actual, string id, int start, int end)
        {
            Assert.IsTrue(actual.HasValue);
            var unload = actual.GetValueOrDefault();
            Assert.AreEqual(id, unload.Id);
            Assert.AreEqual(start, unload.Start);
            Assert.AreEqual(end, unload.End);
        }

        [Test]
        public void EarlierFinishWinsWithWaitingAtSecondBase()
        {
            var b = new Drop("B", 60, 21, 60, 4, 8);
            var result = Plan(Bulk, 100, 10, Near, b, 2, 3);
            Assert.AreEqual(Outcome.Planned, result.Status);
            CheckUnload(result.First, "A", 12, 17);
            CheckUnload(result.Second, "B", 21, 25);
        }

        [Test]
        public void OnlyFarFirstFinishesByClosing()
        {
            var b = new Drop("B", 60, 9, 13, 4, 8);
            var result = Plan(Bulk, 100, 0, Near, b, 5, 3);
            Assert.AreEqual(Outcome.Planned, result.Status);
            CheckUnload(result.First, "B", 9, 13);
            CheckUnload(result.Second, "A", 16, 21);
        }

        [Test]
        public void DirectionCanOutweighInitialDistance()
        {
            var result = Plan(Bulk, 100, 0, Near, Far, 15, 1);
            Assert.AreEqual(Outcome.Planned, result.Status);
            CheckUnload(result.First, "B", 8, 12);
            CheckUnload(result.Second, "A", 13, 18);
        }

        [Test]
        public void TieUsesOrdinalIdInBothInputOrders()
        {
            var lower = new Drop("a", 40, 0, 60, 5, 8);
            foreach (var result in new[] { Plan(Bulk, 100, 0, lower, Far, 1, 1),
                                           Plan(Bulk, 100, 0, Far, lower, 1, 1) })
            {
                Assert.AreEqual(Outcome.Planned, result.Status);
                CheckUnload(result.First, "B", 8, 12);
                CheckUnload(result.Second, "a", 13, 18);
            }
        }

        [Test]
        public void ClosingExcludesStartAndLateFinish()
        {
            Expect(Outcome.NoSolution, Near, new Drop("B", 60, 0, 11, 4, 8));
            Expect(Outcome.NoSolution, Near, new Drop("B", 60, 0, 8, 0, 8));
        }

        [Test]
        public void NoPartialDeliveryOrWrappedSums()
        {
            Expect(Outcome.NoSolution, Near, Far, stock: 99);
            Expect(Outcome.NoSolution, Near, new Drop("B", int.MaxValue, 0, 60, 4, 8), stock: int.MaxValue);
            Expect(Outcome.NoSolution, Near, Far, departure: int.MaxValue);
            Expect(Outcome.NoSolution, Near, Far, ab: int.MaxValue, ba: int.MaxValue);
            Expect(Outcome.NoSolution, Near, new Drop("B", 60, 0, int.MaxValue, int.MaxValue, 8));
        }

        [Test]
        public void InvalidInputIsDistinctFromNoSolution()
        {
            Expect(Outcome.InvalidInput, Near, Near);
            Expect(Outcome.InvalidInput, default, Far);
            Expect(Outcome.InvalidInput, new Drop(" ", 40, 0, 60, 5, 2), Far);
            Expect(Outcome.InvalidInput, new Drop("A", 0, 0, 60, 5, 2), Far);
            Expect(Outcome.InvalidInput, new Drop("A", 40, 5, 5, 5, 2), Far);
            Expect(Outcome.InvalidInput, new Drop("A", 40, -1, 60, 5, 2), Far);
            Expect(Outcome.InvalidInput, new Drop("A", 40, 0, 60, -1, 2), Far);
            Expect(Outcome.InvalidInput, new Drop("A", 40, 0, 60, 5, -1), Far);
            Expect(Outcome.InvalidInput, Near, Far, stock: -1);
            Expect(Outcome.InvalidInput, Near, Far, departure: -1);
            Expect(Outcome.InvalidInput, Near, Far, ab: -1);
            Expect(Outcome.InvalidInput, Near, Far, ba: -1);
        }

        [Test]
        public void FitStopsPlanningBeforeValidation()
        {
            Expect(Outcome.Unknown, Near, Far, declared: null);
            Expect(Outcome.Unknown, Near, Far, declared: (CargoFit.Feature)128);
            Expect(Outcome.Incompatible, Near, Far, declared: CargoFit.Feature.Pallets);
            Expect(Outcome.Incompatible, default, default, declared: CargoFit.Feature.None);
        }
    }
}
