using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LibraryCrateBalance;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic branch ledgers.
    public class B3314Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, long)[] Opening = { ("a", 2L), ("Z", 1L), ("A", 0L) };

        [Test]
        public void CompatibleCountsEachIdOnceAndKeepsIdleBranches()
        {
            var issue = new Entry("x", "Z", Movement.Issue, 4);
            var pickup = new Entry("X", "Z", Movement.Return, 3);
            var entries = new[] { issue, pickup, issue, pickup, new Entry("y", "a", Movement.Return, 2) };
            var result = Calculate(Pallets | CargoFit.Feature.Refrigeration, Opening, entries);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.AreEqual("A,Z,a", string.Join(",", result.Balances.Keys));
            Assert.AreEqual(2L, result.Balances["Z"]);
            Assert.AreEqual(0L, result.Balances["a"]);
            Assert.AreEqual(0L, result.Balances["A"]);
            Assert.AreEqual(false, result.FirstOverReturn.HasValue);
            Assert.AreEqual("x,X,x,X,y", string.Join(",", entries.Select(e => e.Id)));
            Assert.AreEqual(("a", 2L), Opening[0]);
        }

        [Test]
        public void LaterIssueCannotEraseFirstExcess()
        {
            var result = Calculate(Pallets, Opening, new[] {
                new Entry("z", "a", Movement.Return, 5),
                new Entry("a", "a", Movement.Issue, 6),
                new Entry("b", "Z", Movement.Return, 2)
            });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual("z", result.FirstOverReturn.Value.Id);
            Assert.AreEqual("a", result.FirstOverReturn.Value.BranchId);
            Assert.AreEqual(3L, result.Excess);
            Assert.AreEqual(3L, result.Balances["a"]);
            Assert.AreEqual(-1L, result.Balances["Z"]);
        }

        [Test]
        public void RecoveredBranchStillFails()
        {
            var result = Calculate(Pallets, Opening, new[] {
                new Entry("z", "A", Movement.Return, 1),
                new Entry("a", "A", Movement.Issue, 1)
            });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.AreEqual("z", result.FirstOverReturn.Value.Id);
            Assert.AreEqual(0L, result.Balances["A"]);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Calculate(null, null, null).Status);
            Assert.AreEqual(Outcome.Unknown, Calculate((CargoFit.Feature)128, null, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Calculate(CargoFit.Feature.None, null, null).Status);
            Assert.AreEqual(0, Calculate(CargoFit.Feature.LooseBulk, Opening, new Entry[0]).Balances.Count);
        }

        [Test]
        public void ConflictingIdInvalidatesEntireLedger()
        {
            var first = new Entry("x", "A", Movement.Return, 1);
            foreach (var conflict in new[] {
                new Entry("x", "a", Movement.Return, 1),
                new Entry("x", "A", Movement.Issue, 1),
                new Entry("x", "A", Movement.Return, 2)
            })
            {
                var result = Calculate(Pallets, Opening, new[] { first, conflict });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(0, result.Balances.Count);
            }
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            var empty = new Entry[0];
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, Opening, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new[] { (" ", 0L) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new[] { ("a", -1L) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new[] { ("a", 1L), ("a", 1L) }, empty).Status);
            foreach (var bad in new[] {
                new Entry("", "a", Movement.Return, 1),
                new Entry("x", null, Movement.Return, 1),
                new Entry("x", "?", Movement.Return, 1),
                new Entry("x", "a", Movement.Issue, -1),
                new Entry("x", "a", Movement.Return, -1),
                new Entry("x", "a", (Movement)99, 1)
            })
                Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, Opening, new[] { bad }).Status);
        }

        [Test]
        public void RejectsOverflowInBothDirections()
        {
            var max = new Entry("x", "Z", Movement.Issue, long.MaxValue);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, Opening, new[] { max }).Status);
            var returns = new[] {
                new Entry("x", "A", Movement.Return, long.MaxValue),
                new Entry("y", "A", Movement.Return, 2)
            };
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, Opening, returns).Status);
        }
    }
}
