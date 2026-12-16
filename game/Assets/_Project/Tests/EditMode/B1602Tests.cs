using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PalletDoorPassage;

namespace Game.Tests.EditMode
{
    public class B1602Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DeclarationPrecedesGeometry()
        {
            var unknown = Check(null, null, 0, 0, 0, 0, 0, 0);
            var missing = Check(CargoFit.Feature.None, null, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Status);
            Assert.IsEmpty(unknown.Pieces);
            Assert.IsEmpty(missing.Pieces);
        }

        [Test]
        public void HorizontalRotationCannotReduceHeight()
        {
            // WORKING_VALUE, mm
            var pieces = new[] {
                new Piece("A", 1200, 800, 2000, true),
                new Piece("B", 1200, 800, 2001, true),
                new Piece("C", 1200, 800, 2000, false),
                new Piece("D", 800, 800, 2000, true),
                new Piece("E", 1200, 801, 2000, true)
            };
            var original = (Piece[])pieces.Clone();
            var report = Check(Pallets, pieces, 850, 2100, 20, 30, 40, 60);
            Assert.AreEqual(CargoFit.Verdict.Compatible, report.Status);
            CollectionAssert.AreEqual(new[] {
                ("A", Passage.Rotated90), ("B", Passage.TooTall),
                ("C", Passage.RotationForbidden), ("D", Passage.Straight),
                ("E", Passage.TooWide)
            }, report.Pieces);
            CollectionAssert.AreEqual(original, pieces);
        }

        [Test]
        public void RejectsInvalidDataWithoutWrapping()
        {
            const int m = int.MaxValue;
            var max = new Piece("MAX", m, 1, m, false);
            var one = new[] { max };
            Assert.AreEqual(Passage.Straight, Check(Pallets, one, m, m, 0, 0, 0, 0).Pieces[0].Result);
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, 1, 1, 0, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { max, max }, 1, 1, 0, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new Piece[1], 1, 1, 0, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { new Piece("X", 1, 0, 1, false) }, 1, 1, 0, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, one, 1, 1, -1, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, one, 1, 1, m, m, 0, 0));
            Assert.Throws<ArgumentException>(() => Check(Pallets, one, 1, 1, 0, 0, 0, 1));
        }
    }
}
