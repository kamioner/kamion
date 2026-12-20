using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoKimonoBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny manifest i zwroty, kwoty w groszach.
    public class B10514Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly (string, long)[] issued = { ("B", 500), ("A", 800), ("a", 200), ("C", 100) };
        readonly (string, long, long)[] events = { ("B", 99, 50), ("A", 100, 0), ("a", 101, 0) };

        [Test]
        public void IncludesCutoffAndRetainsLateAndMissing()
        {
            var result = Settle(Pallets, issued, events, 100);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var value = result.Result.Value;
            Assert.AreEqual(1600, value.TotalGrosze);
            Assert.AreEqual(1250, value.ReleasedGrosze);
            Assert.AreEqual(350, value.RetainedGrosze);
            Assert.AreEqual(value.TotalGrosze, value.ReleasedGrosze + value.RetainedGrosze);
        }

        [Test]
        public void CapsCostPerKit()
        {
            var sameMinute = new[] { ("B", 100L, long.MaxValue), ("A", 100L, 0L) };
            var value = Settle(Pallets, issued, sameMinute, 100).Result.Value;
            Assert.AreEqual(800, value.ReleasedGrosze);
            Assert.AreEqual(800, value.RetainedGrosze);
        }

        [Test]
        public void RejectsDuplicateAndUnknownReturns()
        {
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issued, new[] { events[0], events[0] }, 100));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issued, new[] { ("X", 1L, 0L) }, 100));
        }

        [Test]
        public void RejectsInvalidManifestAndOverflow()
        {
            var noReturns = Array.Empty<(string, long, long)>();
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { issued[0], issued[0] }, noReturns, 100));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { (" ", 0L) }, noReturns, 100));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("A", -1L) }, noReturns, 100));
            Assert.Throws<OverflowException>(() => Settle(Pallets, new[] { ("A", long.MaxValue), ("B", 1L) }, noReturns, 100));
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, events, 100));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, issued, null, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, issued, events, -1));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issued, new[] { ("A", -1L, 0L) }, 100));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issued, new[] { ("A", 0L, -1L) }, 100));
        }

        [Test]
        public void ChecksCargoBeforeSettlement()
        {
            var unknown = Settle(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Settle(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RepeatsWithoutChangingInputs()
        {
            var kits = issued.Clone();
            var log = events.Clone();
            var first = Settle(Pallets, issued, events, 100);
            Assert.AreEqual(first, Settle(Pallets, issued, events, 100));
            Assert.AreEqual(kits, issued);
            Assert.AreEqual(log, events);
        }
    }
}
