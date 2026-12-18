using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.SeedlingShelves;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions in mm.
    public class B5804Tests
    {
        const Feature P = Feature.Pallets;

        [Test]
        public void ExactFitRoundsEachOpeningBeforeAddingThickness()
        {
            var trays = new[] { new Tray("Z", 95), new Tray("A", 96) };
            var outcome = Arrange(P | Feature.Refrigeration, trays, 239, 25, 5, 7);
            Assert.AreEqual(Verdict.Compatible, outcome.Status);
            var layout = outcome.Result;
            Assert.IsTrue(layout.Fits);
            Assert.IsNull(layout.FirstOutsideId);
            Assert.AreEqual(0, layout.UnusedMm);
            Assert.AreEqual(2, layout.Shelves.Count);
            Assert.AreEqual("Z", layout.Shelves[0].TrayId);
            Assert.AreEqual(0, layout.Shelves[0].BottomMm);
            Assert.AreEqual(100, layout.Shelves[0].OpeningMm);
            Assert.AreEqual("A", layout.Shelves[1].TrayId);
            Assert.AreEqual(107, layout.Shelves[1].BottomMm);
            Assert.AreEqual(125, layout.Shelves[1].OpeningMm);
        }

        [Test]
        public void OneMmShortStopsBeforeSmallerTrayAndRepeats()
        {
            var trays = new[] { new Tray("Z", 95), new Tray("A", 96), new Tray("a", 1) };
            for (int i = 0; i < 2; i++)
            {
                var layout = Arrange(P, trays, 238, 25, 5, 7).Result;
                Assert.IsFalse(layout.Fits);
                Assert.AreEqual("A", layout.FirstOutsideId);
                Assert.AreEqual(131, layout.UnusedMm);
                Assert.AreEqual(1, layout.Shelves.Count);
                Assert.AreEqual("Z", layout.Shelves[0].TrayId);
                Assert.AreEqual("Z", trays[0].Id);
                Assert.AreEqual(96, trays[1].PlantHeightMm);
                Assert.AreEqual("a", trays[2].Id);
            }
        }

        [Test]
        public void EmptyRack()
        {
            var layout = Arrange(P, Array.Empty<Tray>(), 500, 1, 0, 1).Result;
            Assert.IsTrue(layout.Fits);
            Assert.AreEqual(500, layout.UnusedMm);
            Assert.AreEqual(0, layout.Shelves.Count);
        }

        [Test]
        public void WideArithmetic()
        {
            const int max = int.MaxValue;
            var trays = new[] { new Tray("T", max) };
            var layout = Arrange(P, trays, max, max, max, max).Result;
            Assert.AreEqual("T", layout.FirstOutsideId);
            Assert.AreEqual(max, layout.UnusedMm);
            Assert.AreEqual(0, layout.Shelves.Count);
            var pair = new[] { new Tray("B", max - 1), new Tray("C", 1) };
            layout = Arrange(P, pair, max, max - 1, 0, 1).Result;
            Assert.AreEqual("C", layout.FirstOutsideId);
            Assert.AreEqual(0, layout.UnusedMm);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Arrange(null, null, 0, 0, -1, 0);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var flags = Arrange(P | (Feature)8, null, 0, 0, -1, 0);
            Assert.AreEqual(Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Result);
            var blocked = Arrange(Feature.None, null, 0, 0, -1, 0);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void InvalidRack()
        {
            var empty = Array.Empty<Tray>();
            Assert.Throws<ArgumentNullException>(() => Arrange(P, null, 1, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Arrange(P, empty, 0, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Arrange(P, empty, 1, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Arrange(P, empty, 1, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Arrange(P, empty, 1, 1, 0, 0));
        }

        [Test]
        public void InvalidTrayAfterRejection()
        {
            var first = new Tray("X", 10);
            Layout Check(Tray next) => Arrange(P, new[] { first, next }, 5, 1, 0, 1).Result;
            Assert.Throws<ArgumentException>(() => Check(new Tray(null, 1)));
            Assert.Throws<ArgumentException>(() => Check(new Tray(" ", 1)));
            Assert.Throws<ArgumentException>(() => Check(first));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Tray("Y", 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(new Tray("Y", -1)));
        }
    }
}
