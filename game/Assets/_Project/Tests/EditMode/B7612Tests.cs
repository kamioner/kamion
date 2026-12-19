using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotSpare;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic die, revision, positions and stock.
    public class B7612Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Line Part(int position, long count = 1) => new Line("D", "R", position, count);

        [Test]
        public void MissingLastPartLeavesStockForLaterSmallerRequest()
        {
            var stock = new[] { Part(1), Part(2) };
            var first = new Request("Z", Part(1), Part(2), Part(3));
            var run = Dispatch(Pallets, stock, new[] {
                first, new Request("Y", Part(1)), new Request("A", Part(1)) });
            Assert.That(run.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(run.Operation.Decisions, Is.EqualTo(new[] { ("Z", false), ("Y", true), ("A", false) }));
            Assert.That(run.Operation.Remaining, Is.EqualTo(new[] { Part(1, 0), Part(2) }));
            Assert.That(stock, Is.EqualTo(new[] { Part(1), Part(2) }));
            Assert.That(first.Parts, Is.EqualTo(new[] { Part(1), Part(2), Part(3) }));
        }

        [Test]
        public void ExactKeyAndQuantityRequiredBeforeMultiPartShipment()
        {
            var otherDie = new Line("d", "R", 1, 1);
            var otherRevision = new Line("D", "r", 1, 1);
            var stock = new[] { otherDie, otherRevision, Part(2, long.MaxValue), Part(1, 0) };
            var run = Dispatch(Pallets, stock, new[] {
                new Request("x", Part(1)), new Request("X", Part(2), new Line("d", "R", 1, 2)),
                new Request("y", Part(2, long.MaxValue), otherDie) });
            Assert.That(run.Operation.Decisions, Is.EqualTo(new[] { ("x", false), ("X", false), ("y", true) }));
            Assert.That(run.Operation.Remaining, Is.EqualTo(new[] {
                Part(1, 0), Part(2, 0), otherRevision, new Line("d", "R", 1, 0) }));
        }

        [Test]
        public void InvalidDefinitionsThrowEvenAfterAShortage()
        {
            var empty = Array.Empty<Line>();
            var one = new Request("A", Part(1));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, new[] { Part(1), Part(1) }, new[] { one }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, empty, new[] { one, one }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, new[] { Part(1, -1) }, new[] { one }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, empty, new[] { new Request(" ", Part(1)) }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, empty, new[] { new Request("A") }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, empty, new[] { new Request("A", Part(1), Part(1)) }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, empty, new[] { new Request("A", Part(1), Part(0)) }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, empty, new[] { new Request("A", Part(1, 0)) }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, new[] { new Line(null, "R", 1, 1) }, new[] { one }));
            Assert.Throws<ArgumentException>(() => Dispatch(Pallets, new[] { new Line("D", "", 1, 1) }, new[] { one }));
        }

        [Test]
        public void MissingDeclaration()
        {
            var run = Dispatch(null, null, null);
            Assert.That(run.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(run.Operation, Is.Null);
        }

        [Test]
        public void NoPalletSupport()
        {
            var run = Dispatch(CargoFit.Feature.Refrigeration, null, null);
            Assert.That(run.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(run.Operation, Is.Null);
        }
    }
}
