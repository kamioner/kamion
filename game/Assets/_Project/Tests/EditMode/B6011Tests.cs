using System;
using Game.Gameplay;
using NUnit.Framework;
using Room = Game.Gameplay.BilliardRoomClearance;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic room and table dimensions in mm.
    public class B6011Tests
    {
        [TestCase(5000, 4000, 0, 0, 0, 1000, true)]
        [TestCase(4000, 5000, 1000, 0, 0, 0, true)]
        [TestCase(2000, 1000, 3000, 3000, 2000, 4000, false)]
        [TestCase(4999, 4000, 1, 0, 0, 1000, false)]
        [TestCase(6000, 6000, 0, 0, 0, 0, true)]
        public void BothOrientations(int x, int y, int dx, int dy, int rx, int ry, bool fits)
        {
            var input = new Room.Request("Sala-A", x, y, 2000, 1000, 1500);
            var result = Room.Check(input, Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            var layout = result.Layout.Value;
            Assert.AreEqual("Sala-A", layout.RoomId);
            Assert.AreEqual((long)dx, layout.Original.MissingXmm);
            Assert.AreEqual((long)dy, layout.Original.MissingYmm);
            Assert.AreEqual((long)rx, layout.Rotated.MissingXmm);
            Assert.AreEqual((long)ry, layout.Rotated.MissingYmm);
            Assert.AreEqual(fits, layout.Fits);
            Assert.AreEqual(result, Room.Check(input, Feature.Pallets | Feature.Refrigeration));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)9, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void BlockedBeforeGeometry(Feature? declared, Verdict expected)
        {
            var result = Room.Check(default, declared);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Layout.HasValue);
        }

        [TestCase(null)]
        [TestCase(" ")]
        public void InvalidId(string id)
        {
            Assert.Throws<ArgumentException>(() =>
                Room.Check(new Room.Request(id, 1, 1, 1, 1, 1), Feature.Pallets));
        }

        [TestCase(0, 1, 1, 1, 1)]
        [TestCase(1, -1, 1, 1, 1)]
        [TestCase(1, 1, 0, 1, 1)]
        [TestCase(1, 1, 1, -1, 1)]
        [TestCase(1, 1, 1, 1, 0)]
        public void InvalidDimension(int x, int y, int tx, int ty, int cue)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Room.Check(new Room.Request("A", x, y, tx, ty, cue), Feature.Pallets));
        }

        [Test]
        public void MaximumDimensionsDoNotWrap()
        {
            var input = new Room.Request("A", 1, 2, int.MaxValue, 1, int.MaxValue);
            var layout = Room.Check(input, Feature.Pallets).Layout.Value;
            Assert.AreEqual(6442450940L, layout.Original.MissingXmm);
            Assert.AreEqual(6442450939L, layout.Rotated.MissingYmm);
            Assert.IsFalse(layout.Fits);
        }
    }
}
