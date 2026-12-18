using Game.Gameplay;
using NUnit.Framework;
using Row = Game.Gameplay.FencingBays.Row;
using Status = Game.Gameplay.FencingBays.Status;

namespace Game.Tests.EditMode
{
    public class B5109Tests
    {
        // WORKING_VALUE: true oznacza zajęte pole.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Row[] Yard() => new[]
        {
            new Row("A", new[] { true, false }),
            new Row("B", new[] { false, false })
        };

        static void ExpectNone(Row[] rows, int length, CargoFit.Feature? declared, Status expected)
        {
            var result = FencingBays.Find(rows, length, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Match.HasValue);
        }

        [Test]
        public void TwoFitInSecondRow()
        {
            var result = FencingBays.Find(Yard(), 2, Pallets);
            Assert.AreEqual(Status.Found, result.Status);
            var match = result.Match.Value;
            Assert.AreEqual("B", match.RowId);
            Assert.AreEqual(0, match.Start);
            Assert.AreEqual(2, match.EndExclusive);
        }

        [TestCase(3)]
        [TestCase(int.MaxValue)]
        public void NeverSpansRows(int length) =>
            ExpectNone(Yard(), length, Pallets, Status.NoSpace);

        [Test]
        public void UsesFirstRunInInputOrderWithoutReservingIt()
        {
            var cells = new[] { false, true, false, false, false };
            var rows = new[] { new Row("Z", cells), new Row("A", new[] { false, false }) };
            var match = FencingBays.Find(rows, 2, Pallets).Match.Value;
            Assert.AreEqual("Z", match.RowId);
            Assert.AreEqual(2, match.Start);
            Assert.AreEqual(4, match.EndExclusive);
            CollectionAssert.AreEqual(new[] { false, true, false, false, false }, cells);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void RejectsNonPositiveLength(int length) =>
            ExpectNone(Yard(), length, Pallets, Status.InvalidData);

        [Test]
        public void RejectsMissingRows() => ExpectNone(null, 1, Pallets, Status.InvalidData);

        [Test]
        public void EmptyYardHasNoSpace() => ExpectNone(new Row[0], 1, Pallets, Status.NoSpace);

        [Test]
        public void RejectsMissingCells() =>
            ExpectNone(new[] { new Row("A", null) }, 1, Pallets, Status.InvalidData);

        [Test]
        public void RejectsBlankId() =>
            ExpectNone(new[] { new Row(" ", new[] { false }) }, 1, Pallets, Status.InvalidData);

        [Test]
        public void RejectsDuplicateAfterMatch()
        {
            var rows = Yard();
            rows[1] = rows[0];
            ExpectNone(rows, 1, Pallets, Status.InvalidData);
        }

        [Test]
        public void MissingDeclaration() => ExpectNone(Yard(), 2, null, Status.Unknown);

        [Test]
        public void NoPallets() => ExpectNone(Yard(), 2, CargoFit.Feature.None, Status.Incompatible);
    }
}
