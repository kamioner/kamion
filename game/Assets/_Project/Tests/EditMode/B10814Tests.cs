using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.IcefishShelterBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional bonds and repair costs in grosze, continuous minutes.
    public class B10814Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, long)[] Issued = { ("A", 5000), ("a", 7000), ("B", 3000) };
        static readonly (string, long, long)[] None = { };

        [Test]
        public void IncludesCutoffAndHoldsLateBond()
        {
            var result = Settle(Pallets, Issued,
                new[] { ("A", 1439L, 1200L), ("a", 1440L, 0L), ("B", 1441L, 0L) }, 1440);
            Assert.AreEqual(Status.Settled, result.State);
            var balance = result.Result.Value;
            Assert.AreEqual(15000L, balance.TotalGr);
            Assert.AreEqual(10800L, balance.ReleasedGr);
            Assert.AreEqual(4200L, balance.RetainedGr);
            Assert.AreEqual(balance.TotalGr, balance.ReleasedGr + balance.RetainedGr);
        }

        [Test]
        public void CapsRepairPerShelter()
        {
            var balance = Settle(Pallets, Issued,
                new[] { ("A", 0L, long.MaxValue), ("a", 0L, 0L) }, 0).Result.Value;
            Assert.AreEqual(7000L, balance.ReleasedGr);
            Assert.AreEqual(8000L, balance.RetainedGr);
        }

        [Test]
        public void DuplicateReturnRejectsWholeSettlement()
        {
            var result = Settle(Pallets, Issued, new[] { ("A", 1L, 0L), ("A", 2L, 5L) }, 2);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsFalse(result.Result.HasValue);
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, null, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, Issued, null, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, Issued, None, -1).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { (" ", 0L) }, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { ("A", -1L) }, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { ("A", 1L), ("A", 2L) }, None, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, Issued, new[] { ("X", 0L, 0L) }, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, Issued, new[] { ("A", -1L, 0L) }, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, Issued, new[] { ("A", 0L, -1L) }, 0).State);
        }

        [Test]
        public void ChecksTotalBeforeAddition()
        {
            var issued = new[] { ("A", long.MaxValue), ("B", 1L) };
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, issued, None, 0).State);
            Assert.AreEqual(long.MaxValue, Settle(Pallets, new[] { issued[0] }, None, 0).Result.Value.RetainedGr);
        }

        [Test]
        public void ChecksCargoBeforeInputs()
        {
            var unknown = Settle(null, null, null, -1);
            var incompatible = Settle(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.Result.HasValue);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.Result.HasValue);
            Assert.AreEqual(Status.Settled, Settle(Pallets, Issued, None, 0).State);
        }

        [Test]
        public void RepeatableWithoutReorderingOrConsumingInputs()
        {
            var issued = new[] { ("B", 10L), ("A", 20L) };
            var returns = new[] { ("B", 3L, 0L), ("A", 2L, 4L) };
            var first = Settle(Pallets, issued, returns, 2);
            Assert.AreEqual(16L, first.Result.Value.ReleasedGr);
            Assert.AreEqual(first, Settle(Pallets, issued, returns, 2));
            Assert.AreEqual(("B", 10L), issued[0]);
            Assert.AreEqual(("A", 20L), issued[1]);
            Assert.AreEqual(("B", 3L, 0L), returns[0]);
            Assert.AreEqual(("A", 2L, 4L), returns[1]);
        }
    }
}
