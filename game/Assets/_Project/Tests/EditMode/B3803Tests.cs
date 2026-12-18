using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardPressVariety;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample orchard inventory and orders.
    public class B3803Tests
    {
        private const CargoFit.Feature Vehicle = CargoFit.Feature.Pallets;

        private static void Rejected(Result result, Outcome expected)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Picks.Count);
            Assert.IsNull(result.UnfilledCrates);
        }

        [Test]
        public void PicksOldestThenOrdinalUntilFilledWithoutChangingInput()
        {
            var batches = new[] {
                new Batch("a", "G", 4, 9), new Batch("Z", "G", 4, 2),
                new Batch("x", "G", 0, 3), new Batch("b", "G", 0, 8, true),
                new Batch("c", "g", 0, 12), new Batch("d", "G", 5, 1)
            };
            var original = (Batch[])batches.Clone();
            var result = Allocate(Vehicle | CargoFit.Feature.Refrigeration, "G", 6, batches);
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(0, result.UnfilledCrates);
            Assert.AreEqual(3, result.Picks.Count);
            Assert.AreEqual(new Pick("x", 3), result.Picks[0]);
            Assert.AreEqual(new Pick("Z", 2), result.Picks[1]);
            Assert.AreEqual(new Pick("a", 1), result.Picks[2]);
            for (int i = 0; i < batches.Length; i++)
                Assert.AreEqual(original[i], batches[i]);
        }

        [Test]
        public void OtherVarietyCannotCoverShortage()
        {
            var result = Allocate(Vehicle, "G", 7, new[] {
                new Batch("1", "G", 1, 4), new Batch("2", "J", 0, 3)
            });
            Assert.AreEqual(Outcome.Shortage, result.Status);
            Assert.AreEqual(3, result.UnfilledCrates);
            Assert.AreEqual(1, result.Picks.Count);
            Assert.AreEqual(new Pick("1", 4), result.Picks[0]);
        }

        [Test]
        public void NoAvailableStockLeavesWholeOrder()
        {
            foreach (var stock in new[] { new Batch[0], new[] {
                new Batch("1", "G", 0, 0), new Batch("2", "G", 0, 5, true)
            } })
            {
                var result = Allocate(Vehicle, "G", 5, stock);
                Assert.AreEqual(Outcome.Shortage, result.Status);
                Assert.AreEqual(5, result.UnfilledCrates);
                Assert.AreEqual(0, result.Picks.Count);
            }
        }

        [Test]
        public void ExtremeStockAndHarvestTimesDoNotOverflow()
        {
            var result = Allocate(Vehicle, "G", int.MaxValue, new[] {
                new Batch("A", "G", long.MaxValue, int.MaxValue), new Batch("a", "G", 0, 1)
            });
            Assert.AreEqual(Outcome.Fulfilled, result.Status);
            Assert.AreEqual(0, result.UnfilledCrates);
            Assert.AreEqual(2, result.Picks.Count);
            Assert.AreEqual(new Pick("a", 1), result.Picks[0]);
            Assert.AreEqual(new Pick("A", int.MaxValue - 1), result.Picks[1]);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Rejected(Allocate(null, null, 0, null), Outcome.Unknown);
            Rejected(Allocate((CargoFit.Feature)8, null, 0, null), Outcome.Unknown);
            Rejected(Allocate(CargoFit.Feature.None, null, 0, null), Outcome.Incompatible);
            Rejected(Allocate(CargoFit.Feature.LooseBulk, "G", 1,
                new[] { new Batch("1", "G", 0, 1) }), Outcome.Incompatible);
        }

        [Test]
        public void InvalidOrderIsDistinctFromShortage()
        {
            var empty = new Batch[0];
            Rejected(Allocate(Vehicle, "G", 1, null), Outcome.InvalidData);
            Rejected(Allocate(Vehicle, null, 1, empty), Outcome.InvalidData);
            Rejected(Allocate(Vehicle, " ", 1, empty), Outcome.InvalidData);
            Rejected(Allocate(Vehicle, "G", 0, empty), Outcome.InvalidData);
            Rejected(Allocate(Vehicle, "G", -1, empty), Outcome.InvalidData);
        }

        [Test]
        public void ValidatesEvenBlockedAndUnusedDefinitions()
        {
            var first = new Batch("1", "G", 0, 1);
            foreach (var bad in new[] {
                default(Batch), new Batch(" ", "G", 1, 1), new Batch("2", "", 0, 1),
                new Batch("2", "J", -1, 1), new Batch("2", "G", 0, -1, true),
                new Batch("1", "J", 2, 1, true)
            })
                Rejected(Allocate(Vehicle, "G", 1, new[] { first, bad }), Outcome.InvalidData);
        }
    }
}
