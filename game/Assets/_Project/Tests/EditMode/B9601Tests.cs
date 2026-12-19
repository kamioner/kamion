using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ShuttleCourtRoll;

namespace Game.Tests.EditMode
{
    // B-9601: all example dimensions and orders are WORKING_VALUE.
    public class B9601Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsWholeStripsWithoutJoiningAndRepeats()
        {
            var rolls = new[] { new Roll("b", 2900, 100, 100), new Roll("A", 2000, 50, 50) };
            for (int i = 0; i < 2; i++)
            {
                var result = Calculate(Pallets, rolls, 1000, 10, 5);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
                CollectionAssert.AreEqual(new[] { "A", "b" }, result.Output.StripsByRoll.Keys);
                Assert.AreEqual(2, result.Output.StripsByRoll["b"]);
                Assert.AreEqual(1, result.Output.StripsByRoll["A"]);
                Assert.AreEqual(3L, result.Output.Total);
                Assert.AreEqual(2L, result.Output.Missing);
                Assert.AreEqual("b", rolls[0].Id);
            }
        }

        [TestCase(3020, 3)]
        [TestCase(3019, 2)]
        [TestCase(1000, 1)]
        public void NoTrailingKerf(int length, int expected)
        {
            var output = Calculate(Pallets, new[] { new Roll("R", length, 0, 0) }, 1000, 10, 1).Output;
            Assert.AreEqual(expected, output.Total);
            Assert.AreEqual(0L, output.Missing);
        }

        [Test]
        public void ChecksTransportFirst()
        {
            var unknown = Calculate(null, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Output);
            var blocked = Calculate(CargoFit.Feature.None, null, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Output);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var r = new Roll("R", 10, 0, 0);
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { r, r }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Roll(" ", 10, 0, 0) }, 1, 0, 1));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { new Roll("R", 10, int.MaxValue, int.MaxValue) }, 1, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { r }, 0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { r }, 1, -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, new[] { r }, 1, 0, -1));
        }

        [Test]
        public void WidensBeforeAdding()
        {
            var rolls = new[] { new Roll("A", int.MaxValue, 0, 0), new Roll("a", int.MaxValue, 0, 0) };
            Assert.AreEqual(2L * int.MaxValue, Calculate(Pallets, rolls, 1, 0, 0).Output.Total);
            Assert.AreEqual(2L, Calculate(Pallets, rolls, int.MaxValue, int.MaxValue, 0).Output.Total);
        }
    }
}
