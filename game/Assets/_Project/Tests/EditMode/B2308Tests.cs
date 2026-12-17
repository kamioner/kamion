using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.PickupRow;
using static Game.Gameplay.PickupRow.Place;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class B2308Tests
    {
        // WORKING_VALUE: all scenario inputs and expected placements.
        static void Check(Feature? declared, int? count, Row[] rows, Status expected,
            string id = null, int? start = null)
        {
            var result = PickupRow.Plan(declared, count, rows);
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.RowId, Is.EqualTo(id));
            Assert.That(result.Start, Is.EqualTo(start));
        }

        [Test]
        public void DeclarationGatesPlanning()
        {
            var rows = new[] { new Row("A", new[] { Free }) };
            Check(null, 1, rows, Status.Unknown);
            Check(Feature.None, 1, rows, Status.Incompatible);
            Check(Feature.Pallets, 1, rows, Status.Found, "A", 0);
        }

        [Test]
        public void BothBarriersSplitRuns()
        {
            Check(Feature.Pallets, 2, new[] {
                new Row("A", new[] { Free, Occupied, Free, Disabled, Free })
            }, Status.NoFit);
        }

        [Test]
        public void ExactTailBeatsLongerRunWithoutChangingInput()
        {
            var places = new[] { Occupied, Free, Free };
            var rows = new[] {
                new Row("A", new[] { Free, Free, Free }),
                new Row("B", places)
            };
            Check(Feature.Pallets, 2, rows, Status.Found, "B", 1);
            Assert.That(places, Is.EqualTo(new[] { Occupied, Free, Free }));
        }

        [Test]
        public void OrdinalIdPrecedesEarliestStart()
        {
            var rows = new[] {
                new Row("a", new[] { Free, Free }),
                new Row("Z", new[] { Disabled, Free, Free, Occupied, Free, Free })
            };
            Check(Feature.Pallets, 2, rows, Status.Found, "Z", 1);
            Assert.That(rows[0].Id, Is.EqualTo("a"));
        }

        [Test]
        public void MissingEmptyAndInvalidAreDistinct()
        {
            var row = new Row("A", new[] { Disabled, Free });
            var rows = new[] { row };
            Check(Feature.Pallets, null, rows, Status.Unknown);
            Check(Feature.Pallets, 0, rows, Status.Invalid);
            Check(Feature.Pallets, -1, rows, Status.Invalid);
            Check(Feature.Pallets, int.MaxValue, rows, Status.NoFit);
            Check(Feature.Pallets, 1, null, Status.Unknown);
            Check(Feature.Pallets, 1, new Row[0], Status.NoFit);
            Check(Feature.Pallets, 1, new[] { new Row("A", null) }, Status.Unknown);
            Check(Feature.Pallets, 1, new[] { row, row }, Status.Invalid);
            Check(Feature.Pallets, 1, new[] { row, new Row("B", new[] { (Place)99 }) }, Status.Invalid);
        }
    }
}
