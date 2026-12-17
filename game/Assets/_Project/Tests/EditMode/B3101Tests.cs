using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.IceCreamBatchPick;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, quantities and minutes in these examples.
    public class B3101Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void ChecksVehicleBeforeInvalidOrder()
        {
            void Check(Feature? declared, Verdict expected)
            {
                var result = Pick(declared, null, -1, -1, -1, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(Outcome.Skipped, result.Status);
                Assert.AreEqual(0, result.Picks.Count);
                Assert.IsNull(result.Shortage);
            }
            Check(null, Verdict.Unknown);
            Check(Feature.None, Verdict.Incompatible);
            Check(Feature.Pallets, Verdict.Incompatible);
            Check(Feature.Refrigeration, Verdict.Incompatible);
            Check((Feature)8, Verdict.Unknown);
        }

        [Test]
        public void IncludesExactMinimumAndBreaksTiesByOrdinalId()
        {
            var stock = new[]
            {
                new Batch("A", "v", 8, 131),
                new Batch("a", "v", 3, 130),
                new Batch("Z", "v", 2, 130),
                new Batch("B", "v", 9, 129),
                new Batch("C", "V", 9, 130)
            };
            var result = Pick(Both, "v", 6, 100, 30, stock);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(0, result.Shortage);
            Assert.AreEqual(3, result.Picks.Count);
            Assert.AreEqual(("Z", 2), result.Picks[0]);
            Assert.AreEqual(("a", 3), result.Picks[1]);
            Assert.AreEqual(("A", 1), result.Picks[2]);
            Assert.AreEqual("A", stock[0].Id);
            Assert.AreEqual(8, stock[0].Cartons);
        }

        [Test]
        public void DistinguishesPartialFromNoSolutionAtExclusiveExpiry()
        {
            var stock = new[] { new Batch("X", "v", 2, 101), new Batch("Y", "v", 0, 110) };
            var partial = Pick(Both, "v", 5, 100, 0, stock);
            Assert.AreEqual(Outcome.Partial, partial.Status);
            Assert.AreEqual(3, partial.Shortage);
            Assert.AreEqual(1, partial.Picks.Count);
            Assert.AreEqual(("X", 2), partial.Picks[0]);
            var none = Pick(Both, "v", 5, 101, 0, stock);
            Assert.AreEqual(Outcome.NoSolution, none.Status);
            Assert.AreEqual(5, none.Shortage);
            Assert.AreEqual(0, none.Picks.Count);
            var zero = Pick(Both, "v", 0, 100, 0, stock);
            Assert.AreEqual(Outcome.Complete, zero.Status);
            Assert.AreEqual(0, zero.Shortage);
            Assert.AreEqual(0, zero.Picks.Count);
        }

        [Test]
        public void RejectsInvalidDataEvenAfterEnoughStock()
        {
            var valid = new Batch("X", "v", 2, 101);
            var stock = new[] { valid };
            void Invalid(Batch[] batches, string flavor = "v", int count = 1, long at = 100, long min = 1)
            {
                var result = Pick(Both, flavor, count, at, min, batches);
                Assert.AreEqual(Verdict.Compatible, result.Fit);
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.AreEqual(0, result.Picks.Count);
                Assert.IsNull(result.Shortage);
            }
            Invalid(null);
            Invalid(stock, " ");
            Invalid(stock, count: -1);
            Invalid(stock, at: -1);
            Invalid(stock, min: -1);
            Invalid(stock, at: long.MaxValue);
            Invalid(new[] { valid, valid });
            Invalid(new[] { valid, new Batch("", "v", 1, 101) });
            Invalid(new[] { new Batch("Y", null, 1, 101) });
            Invalid(new[] { new Batch("Y", "v", -1, 101) });
            Invalid(new[] { new Batch("Y", "v", 1, -1) });
        }

        [Test]
        public void NeverSumsStockBeyondIntRange()
        {
            var stock = new[] { new Batch("X", "v", 1, long.MaxValue),
                new Batch("Y", "v", int.MaxValue, long.MaxValue) };
            var result = Pick(Both, "v", int.MaxValue, long.MaxValue - 1, 1, stock);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(0, result.Shortage);
            Assert.AreEqual(("X", 1), result.Picks[0]);
            Assert.AreEqual(("Y", int.MaxValue - 1), result.Picks[1]);
        }
    }
}
