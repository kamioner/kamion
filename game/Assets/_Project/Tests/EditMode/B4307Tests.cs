using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightPass;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic IDs and simulation minutes.
    public class B4307Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;

        [TestCase(9L, null, Decision.TooEarly)]
        [TestCase(10L, null, Decision.Active)]
        [TestCase(19L, null, Decision.Active)]
        [TestCase(20L, null, Decision.Expired)]
        [TestCase(14L, 15L, Decision.Active)]
        [TestCase(15L, 15L, Decision.Revoked)]
        [TestCase(16L, 15L, Decision.Revoked)]
        [TestCase(20L, 20L, Decision.Revoked)]
        [TestCase(0L, 0L, Decision.Revoked)]
        public void Entry(long minute, long? revoked, Decision expected)
        {
            var passes = new[] { new Pass("V", "Z", 10, 20, revoked) };
            Assert.That(Check(Load, "V", "Z", minute, passes), Is.EqualTo(expected));
        }

        [Test]
        public void CargoBeforeValidation()
        {
            Assert.That(Check(null, null, null, -1, null), Is.EqualTo(Decision.Unknown));
            Assert.That(Check((CargoFit.Feature)8, null, null, -1, null), Is.EqualTo(Decision.Unknown));
            Assert.That(Check(CargoFit.Feature.None, null, null, -1, null), Is.EqualTo(Decision.Incompatible));
            Assert.That(Check(Load, "V", "Z", 0, null), Is.EqualTo(Decision.InvalidData));
        }

        [Test]
        public void OrdinalPairAndRepeatedEntry()
        {
            var passes = new[] { new Pass("v", "Z", 0, 1), new Pass("V", "z", 0, 1) };
            Assert.That(Check(Load, "V", "Z", 0, passes), Is.EqualTo(Decision.Unassigned));
            Assert.That(Check(Load, "V", "z", 0, passes), Is.EqualTo(Decision.Active));
            Assert.That(Check(Load, "V", "z", 0, passes), Is.EqualTo(Decision.Active));
            Assert.That(passes[0].VehicleId, Is.EqualTo("v"));
            Assert.That(Check(Load, "V", "Z", 0, new Pass[0]), Is.EqualTo(Decision.Unassigned));
        }

        [Test]
        public void RejectBadQuery()
        {
            var empty = new Pass[0];
            Assert.That(Check(Load, " ", "Z", 0, empty), Is.EqualTo(Decision.InvalidData));
            Assert.That(Check(Load, "V", null, 0, empty), Is.EqualTo(Decision.InvalidData));
            Assert.That(Check(Load, "V", "Z", -1, empty), Is.EqualTo(Decision.InvalidData));
        }

        [TestCase("", "A", 0L, 1L, null)]
        [TestCase("B", " ", 0L, 1L, null)]
        [TestCase("B", "A", -1L, 1L, null)]
        [TestCase("B", "A", 1L, 1L, null)]
        [TestCase("B", "A", 2L, 1L, null)]
        [TestCase("B", "A", 0L, 1L, -1L)]
        [TestCase("V", "Z", 2L, 3L, null)]
        public void RejectBadRowAfterMatch(string vehicle, string zone, long from, long until, long? revoked)
        {
            var passes = new[] { new Pass("V", "Z", 0, 1), new Pass(vehicle, zone, from, until, revoked) };
            Assert.That(Check(Load, "V", "Z", 0, passes), Is.EqualTo(Decision.InvalidData));
        }

        [Test]
        public void LargestMinute()
        {
            var passes = new[] { new Pass("V", "Z", long.MaxValue - 1, long.MaxValue) };
            Assert.That(Check(Load, "V", "Z", long.MaxValue - 1, passes), Is.EqualTo(Decision.Active));
            Assert.That(Check(Load, "V", "Z", long.MaxValue, passes), Is.EqualTo(Decision.Expired));
        }
    }
}
