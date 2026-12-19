using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileShade;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic orders and stocks.
    public class B7101Tests
    {
        private static Line[] Order() => new[] { new Line("flat", 4), new Line("corner", 2) };
        private static Firing Batch(string id, int flat, int corner) =>
            new Firing(id, new[] { new Line("flat", flat), new Line("corner", corner) });

        [Test]
        public void MinimumCountsOnlyRequestedShapes()
        {
            var b = new Firing("B", new[] { new Line("corner", 3), new Line("flat", 4),
                new Line("cap", int.MaxValue) });
            var result = Select(Pallets | Refrigeration, Order(),
                new[] { Batch("A", 5, 3), b, Batch("C", 4, 1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual("B", result.Selection.Value.FiringId);
            Assert.AreEqual(1L, result.Selection.Value.Surplus);
        }

        [Test]
        public void ExactTieIsOrdinalAndRepeatable()
        {
            var order = Order();
            var batches = new[] { Batch("a", 4, 2), Batch("Z", 4, 2) };
            var first = Select(Pallets, order, batches).Selection.Value;
            Assert.AreEqual("Z", first.FiringId);
            Assert.AreEqual(0L, first.Surplus);
            Assert.AreEqual(first, Select(Pallets, order, batches).Selection.Value);
            Assert.AreEqual(first, Select(Pallets, order, new[] { batches[1], batches[0] }).Selection.Value);
            Assert.AreEqual("a", batches[0].Id);
            Assert.AreEqual("flat", order[0].ShapeId);
            Assert.AreEqual(4, batches[1].Stock[0].Pieces);
        }

        [Test]
        public void NeverPoolsFirings()
        {
            var result = Select(Pallets, Order(), new[] { Batch("A", 4, 1), Batch("B", 0, 1) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsNull(result.Selection);
            Assert.IsNull(Select(Pallets, Order(), Array.Empty<Firing>()).Selection);
            Assert.IsNull(Select(Pallets, Order(), new[] {
                new Firing("A", new[] { new Line("flat", 6) }) }).Selection);
        }

        [Test]
        public void WideSum()
        {
            var result = Select(Pallets, Order(), new[] { Batch("A", int.MaxValue, int.MaxValue) });
            Assert.AreEqual(2L * int.MaxValue - 6, result.Selection.Value.Surplus);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Select(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Selection);
            var invalid = Select((CargoFit.Feature)128, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Selection);
            var blocked = Select(LooseBulk, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Selection);
        }

        [Test]
        public void InvalidDefinitions()
        {
            var good = Batch("A", 4, 2);
            var duplicate = new[] { new Line("flat", 1), new Line("flat", 2) };
            var stock = new[] { good };
            Assert.Throws<ArgumentException>(() => Select(Pallets, null, stock));
            Assert.Throws<ArgumentException>(() => Select(Pallets, Array.Empty<Line>(), stock));
            Assert.Throws<ArgumentNullException>(() => Select(Pallets, Order(), null));
            Assert.Throws<ArgumentException>(() => Select(Pallets, duplicate, stock));
            Assert.Throws<ArgumentException>(() => Select(Pallets, new[] { new Line(" ", 1) }, stock));
            Assert.Throws<ArgumentException>(() => Select(Pallets, new[] { new Line("flat", 0) }, stock));
            Assert.Throws<ArgumentException>(() => Select(Pallets, Order(), new[] { good, good }));
            Assert.Throws<ArgumentException>(() => Select(Pallets, Order(), new[] { good, Batch(null, 4, 2) }));
            Assert.Throws<ArgumentException>(() => Select(Pallets, Order(), new[] { new Firing("B", null) }));
            Assert.Throws<ArgumentException>(() => Select(Pallets, Order(), new[] { good, Batch("B", -1, 2) }));
            Assert.Throws<ArgumentException>(() => Select(Pallets, Order(), new[] { new Firing("B", duplicate) }));
            Assert.Throws<ArgumentException>(() => Select(Pallets, Order(), new[] {
                new Firing("B", new[] { new Line(null, 1) }) }));
        }
    }
}
