using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.GritBatchPick;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional scenario, minutes from the same simulation epoch.
    public class B3405Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        static readonly Batch Salt = new Batch("S", "salt", 5, 40, false);

        [Test]
        public void SkipsHoldAndTakesOnlyRemainder()
        {
            var stock = new[] {
                new Batch("A", "salt", 8, 60, false),
                new Batch("H", "salt", 1, 200, true),
                new Batch("P", "sand", 2, 100, false), Salt
            };
            var before = (Batch[])stock.Clone();
            var r = Plan(Bulk, "salt", 55, stock, 10, 5, 10, 15);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Filled, r.Status);
            Assert.AreEqual(0L, r.MissingKg);
            Assert.AreEqual(2, r.Picks.Count);
            Assert.AreEqual(("S", 40L), r.Picks[0]);
            Assert.AreEqual(("A", 15L), r.Picks[1]);
            for (int i = 0; i < stock.Length; i++)
                Assert.AreEqual(before[i], stock[i]);
        }

        [Test]
        public void ExactStock()
        {
            var r = Plan(Bulk, "salt", 40, new[] { Salt }, 5, 1, 0, 10);
            Assert.AreEqual(Outcome.Filled, r.Status);
            Assert.AreEqual(("S", 40L), r.Picks[0]);
            Assert.AreEqual(0L, r.MissingKg);
        }

        [Test]
        public void ShortageExcludesLaterDeliveriesAndEmptyStock()
        {
            var stock = new[] { Salt, new Batch("F", "salt", 6, 90, false),
                new Batch("E", "salt", 0, 0, false) };
            var r = Plan(Bulk, "salt", 60, stock, 5, 2, 0, 10);
            Assert.AreEqual(Outcome.Shortage, r.Status);
            Assert.AreEqual(1, r.Picks.Count);
            Assert.AreEqual(("S", 40L), r.Picks[0]);
            Assert.AreEqual(20L, r.MissingKg);
            Assert.AreEqual(60L, Plan(Bulk, "sand", 60, stock, 5, 2, 0, 10).MissingKg);
        }

        [Test]
        public void OrdinalTieWithStockAboveLongMax()
        {
            var stock = new[] { new Batch("a", "salt", 5, long.MaxValue, false),
                new Batch("Z", "salt", 5, 1, false) };
            var r = Plan(Bulk, "salt", long.MaxValue, stock, 5, 1, 0, 10);
            Assert.AreEqual(("Z", 1L), r.Picks[0]);
            Assert.AreEqual(("a", long.MaxValue - 1), r.Picks[1]);
            Assert.AreEqual(0L, r.MissingKg);
        }

        [Test]
        public void CargoGate()
        {
            var unknown = Plan(null, "salt", 1, new[] { Salt }, 5, 1, 0, 10);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotPlanned, unknown.Status);
            Assert.AreEqual(0, unknown.Picks.Count);
            Assert.AreEqual(null, unknown.MissingKg);
            var rejected = Plan(CargoFit.Feature.None, "salt", 1, new[] { Salt }, 5, 1, 0, 10);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Fit);
            Assert.AreEqual(Outcome.NotPlanned, rejected.Status);
            Assert.AreEqual(0, rejected.Picks.Count);
            Assert.AreEqual(null, rejected.MissingKg);
        }

        [Test]
        public void RejectsInvalidRowsEvenAfterEnoughStock()
        {
            foreach (var bad in new[] { Salt, default(Batch), new Batch(" ", "salt", 0, 1, false),
                new Batch("B", "", 0, 1, false), new Batch("B", "salt", -1, 1, false),
                new Batch("B", "sand", 0, -1, true) })
            {
                var r = Plan(Bulk, "salt", 1, new[] { Salt, bad }, 5, 1, 0, 10);
                Assert.AreEqual(Outcome.InvalidInput, r.Status);
                Assert.AreEqual(0, r.Picks.Count);
                Assert.AreEqual(null, r.MissingKg);
            }
        }

        [Test]
        public void RequestAndWindowBoundaries()
        {
            var stock = new[] { Salt };
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "", 1, stock, 5, 1, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", -1, stock, 5, 1, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, null, 5, 1, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, stock, 5, -1, 0, 10).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, stock, 5, 1, 5, 5).Status);
            Assert.AreEqual(Outcome.InvalidInput, Plan(Bulk, "salt", 1, stock, long.MaxValue - 1, 2, 0, long.MaxValue).Status);
            Assert.AreEqual(Outcome.OutsideWindow, Plan(Bulk, "salt", 1, stock, 5, 1, 6, 10).Status);
            Assert.AreEqual(Outcome.OutsideWindow, Plan(Bulk, "salt", 1, stock, 10, 0, 0, 10).Status);
            Assert.AreEqual(Outcome.OutsideWindow, Plan(Bulk, "salt", 1, stock, 9, 2, 0, 10).Status);
            Assert.AreEqual(Outcome.Filled, Plan(Bulk, "salt", 0, stock, 5, 0, 0, 10).Status);
        }
    }
}
