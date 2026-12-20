using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmDeposit;

namespace Game.Tests
{
    // WORKING_VALUE: fictional cassette IDs, branch IDs and deposits in grosze.
    public sealed class B8414Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, bool)[] NoReturns = Array.Empty<(string, bool)>();

        [Test]
        public void GroupsOutstandingByIssuingBranchInOrdinalOrder()
        {
            var issued = new[] { ("a", "z", 300L), ("A", "B", 200L), ("b", "z", 100L) };
            var before = Settle(Pallets, issued, NoReturns).Result;
            Assert.AreEqual(0L, before.PayoutGrosze);
            Assert.AreEqual(400L, before.OutstandingGroszeByBranch["z"]);
            Assert.AreEqual(200L, before.OutstandingGroszeByBranch["B"]);
            var after = Settle(Pallets, issued, new[] { ("A", true), ("a", false), ("b", true) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, after.Status);
            Assert.AreEqual(300L, after.Result.PayoutGrosze);
            CollectionAssert.AreEqual(new[] { "B", "z" }, after.Result.OutstandingGroszeByBranch.Keys);
            Assert.AreEqual(0L, after.Result.OutstandingGroszeByBranch["B"]);
            Assert.AreEqual(300L, after.Result.OutstandingGroszeByBranch["z"]);
        }

        [Test]
        public void RejectionDoesNotBlockAcceptanceAndDuplicateDoesNotPayAgain()
        {
            var issued = new[] { ("x", "Z", 125L) };
            var events = new[] { ("x", false), ("x", true), ("x", true) };
            var original = events.ToArray();
            foreach (int count in new[] { 1, 2, 3 })
            {
                var result = Settle(Pallets, issued, events.Take(count).ToArray()).Result;
                Assert.AreEqual(count == 1 ? 0L : 125L, result.PayoutGrosze);
                Assert.AreEqual(count == 1 ? 125L : 0L, result.OutstandingGroszeByBranch["Z"]);
            }
            var replay = Settle(Pallets, issued, events).Result;
            Assert.AreEqual(125L, replay.PayoutGrosze);
            Assert.AreEqual(0L, replay.OutstandingGroszeByBranch["Z"]);
            CollectionAssert.AreEqual(original, events);
            CollectionAssert.AreEqual(new[] { ("x", "Z", 125L) }, issued);
        }

        [Test]
        public void ChecksCargoBeforeReadingData()
        {
            var unknown = Settle(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var incompatible = Settle(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReferencesEvenForRejectedReturns()
        {
            var issued = new[] { ("x", "A", 0L) };
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, NoReturns));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, issued, null));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { (" ", "A", 1L) }, NoReturns));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("x", "", 1L) }, NoReturns));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { ("x", "A", -1L) }, NoReturns));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { ("x", "A", 1L), ("x", "B", 2L) }, NoReturns));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, issued, new[] { ("X", false) }));
            Assert.AreEqual(0L, Settle(Pallets, issued, NoReturns).Result.OutstandingGroszeByBranch["A"]);
        }

        [Test]
        public void ChecksBranchAndPayoutOverflowSeparately()
        {
            var first = ("x", "A", long.MaxValue);
            Assert.Throws<OverflowException>(() => Settle(Pallets, new[] { first, ("y", "A", 1L) }, NoReturns));
            var issued = new[] { first, ("y", "B", 1L) };
            var result = Settle(Pallets, issued, new[] { ("x", true), ("x", true) }).Result;
            Assert.AreEqual(long.MaxValue, result.PayoutGrosze);
            Assert.Throws<OverflowException>(() => Settle(Pallets, issued, new[] { ("x", true), ("y", true) }));
        }
    }
}
