using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PetanqueLoanSetBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional bonds and repairs in grosze, time in simulation minutes.
    public class B10414Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private readonly (string, long)[] issued = { ("b", 500), ("A", 800), ("a", 300), ("C", 100) };
        private readonly (string, long, long)[] events = { ("b", 1439, 125), ("A", 1440, 0), ("a", 1441, 0) };

        [Test]
        public void IncludesCutoffAndRetainsLateAndOutstanding()
        {
            Assert.AreEqual(Status.Settled, Settle(Pallets, issued, events, 1440, out var result));
            var balance = result.Value;
            Assert.AreEqual(1700L, balance.TotalGr);
            Assert.AreEqual(1175L, balance.ReleasedGr);
            Assert.AreEqual(525L, balance.RetainedGr);
            Assert.AreEqual(balance.TotalGr, balance.ReleasedGr + balance.RetainedGr);
        }

        [Test]
        public void CapsRepairPerSet()
        {
            var repairs = new[] { ("b", 0L, long.MaxValue), ("A", 0L, 0L) };
            Assert.AreEqual(Status.Settled, Settle(Pallets, issued, repairs, 0, out var result));
            Assert.AreEqual(800L, result.Value.ReleasedGr);
            Assert.AreEqual(900L, result.Value.RetainedGr);
        }

        [Test]
        public void ChecksPalletsBeforeData()
        {
            Assert.AreEqual(Status.Unknown, Settle(null, null, null, -1, out var unknown));
            Assert.IsNull(unknown);
            Assert.AreEqual(Status.Incompatible, Settle(CargoFit.Feature.None, issued, events, 1440, out var blocked));
            Assert.IsNull(blocked);
            Assert.AreEqual(Status.Settled, Settle(Pallets, issued, events, 1440, out var ok));
            Assert.IsTrue(ok.HasValue);
        }

        private static void Invalid((string, long)[] sets, (string, long, long)[] rows, long minute = 1440)
        {
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, sets, rows, minute, out var result));
            Assert.IsNull(result);
        }

        [Test]
        public void RejectsDuplicateAndUnknownReturns()
        {
            Invalid(issued, new[] { events[0], events[0] });
            Invalid(issued, new[] { events[0], ("b", 1441L, 0L) });
            Invalid(issued, new[] { ("B", 0L, 0L) });
        }

        [Test]
        public void RejectsInvalidInputAndOverflow()
        {
            Invalid(null, events);
            Invalid(issued, null);
            Invalid(issued, events, -1);
            Invalid(issued, new[] { ("b", -1L, 0L) });
            Invalid(issued, new[] { ("b", 0L, -1L) });
            var empty = System.Array.Empty<(string, long, long)>();
            Invalid(new[] { (" ", 0L) }, empty);
            Invalid(new[] { ("b", -1L) }, empty);
            Invalid(new[] { issued[0], issued[0] }, empty);
            Invalid(new[] { ("a", long.MaxValue), ("b", 1L) }, empty);
        }

        [Test]
        public void RepeatsWithoutChangingInputs()
        {
            var sets = ((string, long)[])issued.Clone();
            var rows = ((string, long, long)[])events.Clone();
            Assert.AreEqual(Status.Settled, Settle(Pallets, issued, events, 1440, out var first));
            Assert.AreEqual(Status.Settled, Settle(Pallets, issued, events, 1440, out var second));
            Assert.AreEqual(first, second);
            CollectionAssert.AreEqual(sets, issued);
            CollectionAssert.AreEqual(rows, events);
        }
    }
}
