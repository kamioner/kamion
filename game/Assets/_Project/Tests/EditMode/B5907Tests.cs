using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GlazeLoadAccess;

namespace Game.Tests.EditMode
{
    public sealed class B5907Tests
    {
        // WORKING_VALUE: synthetic stops and pallet IDs.
        const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        readonly string[] stops = { "Z", "a", "A" };

        [Test]
        public void NearestEarlierStopWinsAndBlockersStayInDoorOrder()
        {
            var row = new[] { new Pallet("z", "A"), new Pallet("x", "A"),
                new Pallet("y", "a"), new Pallet("b", "Z") };
            var expected = new[] { new Blockage("z", "y"), new Blockage("x", "y"),
                new Blockage("y", "b"), new Blockage("B", "C") };
            var rows = new[] { row, new[] { new Pallet("B", "a"), new Pallet("C", "Z") } };
            var original = (Pallet[])row.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Check(Load | CargoFit.Feature.Refrigeration, stops, rows);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                CollectionAssert.AreEqual(expected, result.Blockages);
            }
            CollectionAssert.AreEqual(original, row);
            CollectionAssert.AreEqual(new[] { "Z", "a", "A" }, stops);
        }

        [Test]
        public void EqualStopsAndAdjacentRowsAreClear()
        {
            var rows = new[] { new[] { new Pallet("p", "A"), new Pallet("P", "A") },
                new[] { new Pallet("q", "Z"), new Pallet("r", "a") } };
            Assert.IsEmpty(Check(Load, stops, rows).Blockages);
            Assert.IsEmpty(Check(Load, Array.Empty<string>(), new[] { Array.Empty<Pallet>() }).Blockages);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Assert.AreEqual(CargoFit.Verdict.Unknown, Check(null, null, null).Status);
            Assert.IsNull(Check(null, null, null).Blockages);
            var unknown = Check(Load | (CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Blockages);
            var incompatible = Check(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Blockages);
        }

        [Test]
        public void RejectsMissingCollectionsAndDuplicateDefinitions()
        {
            var row = new[] { new Pallet("p", "Z") };
            Assert.Throws<ArgumentNullException>(() => Check(Load, null, new[] { row }));
            Assert.Throws<ArgumentNullException>(() => Check(Load, stops, null));
            Assert.Throws<ArgumentException>(() => Check(Load, stops, new Pallet[][] { null }));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { "Z", "Z" }, new[] { row }));
            Assert.Throws<ArgumentException>(() => Check(Load, stops, new[] { row, row }));
            Assert.Throws<ArgumentException>(() => Check(Load, stops, new[] { new[] { new Pallet("p", "?") } }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void RejectsMissingIds(string id)
        {
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { id }, Array.Empty<Pallet[]>()));
            Assert.Throws<ArgumentException>(() => Check(Load, stops, new[] { new[] { new Pallet(id, "Z") } }));
            Assert.Throws<ArgumentException>(() => Check(Load, stops, new[] { new[] { new Pallet("p", id) } }));
        }
    }
}
