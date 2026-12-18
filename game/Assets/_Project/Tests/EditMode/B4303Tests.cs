using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightDoors;

namespace Game.Tests.EditMode
{
    public class B4303Tests
    {
        // WORKING_VALUE: synthetic dimensions in mm. Usable opening is 800 x 1200.
        static readonly Door Opening = new Door(840, 1260, 20, 30);
        const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [TestCase(800, 900, 1200, false, Orientation.Straight)]
        [TestCase(800, 700, 1200, true, Orientation.Straight)]
        [TestCase(801, 800, 1200, true, Orientation.Rotated)]
        [TestCase(801, 800, 1200, false, Orientation.NoRoom)]
        [TestCase(801, 801, 1200, true, Orientation.NoRoom)]
        [TestCase(700, 600, 1201, true, Orientation.NoRoom)]
        [TestCase(900, 600, 1201, true, Orientation.NoRoom)]
        public void Passage(int width, int depth, int height, bool turn, Orientation expected)
        {
            var result = Check(Load, Opening, new[] { new Pallet("p", width, depth, height, turn) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(expected, result.Results[0].Passage);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void SkipsGeometry(int? flags, CargoFit.Verdict expected)
        {
            var result = Check((CargoFit.Feature?)flags, default, null);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(0, result.Results.Count);
        }

        [Test]
        public void SortsAllResultsWithoutMovingPallets()
        {
            var input = new[] { new Pallet("a", 900, 700, 900, true), new Pallet("Z", 901, 900, 900, true) };
            var result = Check(Load | CargoFit.Feature.Refrigeration, Opening, input).Results;
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(("Z", Orientation.NoRoom), result[0]);
            Assert.AreEqual(("a", Orientation.Rotated), result[1]);
            Assert.AreEqual("a", input[0].Id);
        }

        [TestCase(int.MaxValue, 0)]
        [TestCase(0, int.MaxValue)]
        public void ExcessClearanceDoesNotWrap(int side, int vertical)
        {
            var door = new Door(840, 1260, side, vertical);
            var result = Check(Load, door, new[] { new Pallet("p", 1, 1, 1, true) });
            Assert.AreEqual(Orientation.NoRoom, result.Results[0].Passage);
        }

        [TestCase(0, 1, 0, 0)]
        [TestCase(1, -1, 0, 0)]
        [TestCase(1, 1, -1, 0)]
        [TestCase(1, 1, 0, -1)]
        public void InvalidDoor(int width, int height, int side, int vertical)
        {
            var door = new Door(width, height, side, vertical);
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Load, door, new[] { new Pallet("p", 1, 1, 1, false) }));
        }

        [TestCase(0, 1, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 1, 0)]
        public void InvalidPallet(int width, int depth, int height)
        {
            var pallet = new Pallet("p", width, depth, height, false);
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Load, Opening, new[] { pallet }));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("p")]
        public void MissingOrRepeatedId(string id)
        {
            var input = new[] { new Pallet("p", 900, 900, 900, false), new Pallet(id, 1, 1, 1, false) };
            Assert.Throws<ArgumentException>(() => Check(Load, Opening, input));
        }

        [Test]
        public void MissingLoad()
        {
            Assert.Throws<ArgumentNullException>(() => Check(Load, Opening, null));
            Assert.Throws<ArgumentException>(() => Check(Load, Opening, Array.Empty<Pallet>()));
        }
    }
}
