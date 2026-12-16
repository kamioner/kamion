using NUnit.Framework;
using static Game.Gameplay.PalletExitBlockers;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B1611Tests
    {
        // WORKING_VALUE: synthetic dimensions in mm.
        static readonly Pallet Target = new Pallet("cel", 50, 80, 50, 20);

        [Test]
        public void DeclarationPrecedesGeometry()
        {
            Assert.AreEqual(Status.Unknown, Check(null, 0, 0, null, null).State);
            Assert.AreEqual(Status.Unknown, Check((F)8, 0, 0, null, null).State);
            Assert.AreEqual(Status.Incompatible, Check(F.None, 0, 0, null, null).State);
            Assert.AreEqual(Status.InvalidInput, Check(F.Pallets, 150, 120, null, "cel").State);
        }

        [Test]
        public void ReturnsDoorFirstIncludingOneMillimetreOverlap()
        {
            var input = new[] { Target, new Pallet("za", 50, 100, 50, 20),
                new Pallet("blisko", 99, 60, 30, 20), new Pallet("bok", 0, 0, 50, 20),
                new Pallet("drzwi", 50, 0, 20, 20) };
            var before = (Pallet[])input.Clone();
            var result = Check(F.Pallets, 150, 120, input, "cel");
            Assert.AreEqual(Status.Compatible, result.State);
            CollectionAssert.AreEqual(new[] { "drzwi", "blisko" }, result.Ids);
            CollectionAssert.AreEqual(before, input);
            Assert.IsEmpty(Check(F.Pallets, 150, 120, input, "drzwi").Ids);
        }

        [Test]
        public void SameDistanceOrdersLeftFirst()
        {
            var input = new[] { Target, new Pallet("a", 75, 0, 25, 20), new Pallet("z", 50, 0, 25, 20) };
            CollectionAssert.AreEqual(new[] { "z", "a" },
                Check(F.Pallets | F.Refrigeration, 150, 120, input, "cel").Ids);
        }

        [Test]
        public void RejectsInvalidLayoutsAndOverflow()
        {
            foreach (var bad in new[] {
                new Pallet("cel", 0, 0, 1, 1), new Pallet(" ", 0, 0, 1, 1),
                new Pallet("x", 50, 79, 1, 2), new Pallet("x", -1, 0, 1, 1),
                new Pallet("x", 0, 0, 0, 1), new Pallet("x", 0, 0, 1, -1),
                new Pallet("x", int.MaxValue, 0, 1, 1), new Pallet("x", 0, int.MaxValue, 1, 1) })
                Assert.AreEqual(Status.InvalidInput, Check(F.Pallets, int.MaxValue, int.MaxValue,
                    new[] { Target, bad }, "cel").State);

            Assert.AreEqual(Status.InvalidInput, Check(F.Pallets, 150, 120, new[] { Target }, "x").State);
            Assert.AreEqual(Status.InvalidInput, Check(F.Pallets, 99, 120, new[] { Target }, "cel").State);
        }
    }
}
