using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PetanqueJackSets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — fikcyjne partie turniejowe.
    public class B10402Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CombinesMatchingLotsAndRepeatsWithoutReordering()
        {
            var lots = new[] {
                new Lot("1", "a", "S", "K", 8, 1),
                new Lot("2", "Z", "S", "K", 2, 3),
                new Lot("3", "Z", "S", "K", 5, 1)
            };
            var original = (Lot[])lots.Clone();
            var first = Calculate(Pallets, lots);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Complete, first.Status);
            Assert.AreEqual(3L, first.Value.TotalSets);
            Assert.AreEqual(2, first.Value.Groups.Count);
            Assert.AreEqual(("Z", "S", "K", 2L, 1L, 2L), first.Value.Groups[0]);
            Assert.AreEqual(("a", "S", "K", 1L, 5L, 0L), first.Value.Groups[1]);
            var again = Calculate(Pallets, lots);
            Assert.AreEqual(first.Value.TotalSets, again.Value.TotalSets);
            CollectionAssert.AreEqual(first.Value.Groups, again.Value.Groups);
            CollectionAssert.AreEqual(original, lots);
        }

        [Test]
        public void ThreeBoulesCannotBorrowAnotherJack()
        {
            var answer = Calculate(Pallets, new[] {
                new Lot("1", "A", "S", "K", 3, 0),
                new Lot("2", "B", "S", "K", 0, 1),
                new Lot("3", "A", "T", "K", 0, 1),
                new Lot("4", "A", "S", "L", 0, 1)
            });
            Assert.AreEqual(Outcome.NoCompleteSet, answer.Status);
            Assert.AreEqual(0L, answer.Value.TotalSets);
            CollectionAssert.AreEqual(new[] {
                ("A", "S", "K", 0L, 3L, 0L), ("A", "S", "L", 0L, 0L, 1L),
                ("A", "T", "K", 0L, 0L, 1L), ("B", "S", "K", 0L, 0L, 1L)
            }, answer.Value.Groups);
        }

        [Test]
        public void ChecksCargoBeforeInput()
        {
            var unknown = Calculate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Value);
            var missing = Calculate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Fit);
            Assert.AreEqual(Outcome.Blocked, missing.Status);
            Assert.IsNull(missing.Value);
        }

        [Test]
        public void RejectsInvalidLotsAndOverflow()
        {
            var full = new Lot("1", "A", "S", "K", long.MaxValue, long.MaxValue);
            Invalid(null);
            Invalid(new Lot(" ", "A", "S", "K", 1, 0));
            Invalid(new Lot("1", null, "S", "K", 1, 0));
            Invalid(new Lot("1", "A", "", "K", 1, 0));
            Invalid(new Lot("1", "A", "S", " ", 1, 0));
            Invalid(new Lot("1", "A", "S", "K", -1, 0));
            Invalid(new Lot("1", "A", "S", "K", 0, -1));
            Invalid(full, new Lot("1", "B", "S", "K", 1, 1));
            Invalid(full, new Lot("2", "A", "S", "K", 1, 0));
            Invalid(full, new Lot("2", "A", "S", "K", 0, 1));
            Invalid(full, new Lot("2", "B", "S", "K", long.MaxValue, long.MaxValue),
                new Lot("3", "C", "S", "K", long.MaxValue, long.MaxValue),
                new Lot("4", "D", "S", "K", 6, 2));
        }

        private static void Invalid(params Lot[] lots)
        {
            var answer = Calculate(Pallets, lots);
            Assert.AreEqual(Outcome.InvalidData, answer.Status);
            Assert.IsNull(answer.Value);
        }
    }
}
