using NUnit.Framework;
using static Game.Gameplay.LibraryCrateRows;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B3305Tests
    {
        // WORKING_VALUE: synthetic books and crate dimensions.
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void PreservesOrderAndReportsSlack()
        {
            var books = new[] { ("Z", 35), ("A", 25), ("B", 15) };
            var result = Plan(Pallets | Feature.Refrigeration, 50, books);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(2, result.Rows.Count);
            Assert.AreEqual((0, 1, 15), result.Rows[0]);
            Assert.AreEqual((1, 3, 10), result.Rows[1]);
            CollectionAssert.AreEqual(new[] { ("Z", 35), ("A", 25), ("B", 15) }, books);
        }

        [Test]
        public void ExactLastRowDoesNotOpenAnotherCrate()
        {
            var result = Plan(Pallets, 50, new[] { ("A", 40), ("B", 20), ("C", 30) });
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(2, result.Rows.Count);
            Assert.AreEqual((0, 1, 10), result.Rows[0]);
            Assert.AreEqual((1, 3, 0), result.Rows[1]);
        }

        [Test]
        public void CannotOverflowWhenStartingNextRow()
        {
            var result = Plan(Pallets, int.MaxValue, new[] { ("A", int.MaxValue), ("B", 1) });
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.AreEqual(2, result.Rows.Count);
            Assert.AreEqual((0, 1, 0), result.Rows[0]);
            Assert.AreEqual((1, 2, int.MaxValue - 1), result.Rows[1]);
        }

        static void CheckEmpty(Status expected, Feature? declared, int capacity,
            params (string Id, int ThicknessMm)[] books)
        {
            var result = Plan(declared, capacity, books);
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(0, result.Rows.Count);
        }

        [Test]
        public void NoBooksNeedNoCrates() => CheckEmpty(Status.Success, Pallets, 50);

        [Test]
        public void OversizeCancelsAllRows() =>
            CheckEmpty(Status.NoSolution, Pallets, 50, ("A", 45), ("B", 10), ("C", 51));

        [Test]
        public void UnknownSkipsValidation() => CheckEmpty(Status.Unknown, null, 0, null);

        [Test]
        public void IncompatibleSkipsValidation() => CheckEmpty(Status.Incompatible, Feature.None, 0, null);

        [Test]
        public void RejectsInvalidInput()
        {
            CheckEmpty(Status.InvalidData, Pallets, 0, ("A", 1));
            CheckEmpty(Status.InvalidData, Pallets, -1, ("A", 1));
            CheckEmpty(Status.InvalidData, Pallets, 50, null);
            CheckEmpty(Status.InvalidData, Pallets, 50, ("", 1));
            CheckEmpty(Status.InvalidData, Pallets, 50, (" ", 1));
            CheckEmpty(Status.InvalidData, Pallets, 50, (null, 1));
            CheckEmpty(Status.InvalidData, Pallets, 50, ("A", 0));
            CheckEmpty(Status.InvalidData, Pallets, 50, ("A", 51), ("B", -1));
        }
    }
}
