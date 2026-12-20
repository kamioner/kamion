using Game.Gameplay;
using NUnit.Framework;
using Bond = Game.Gameplay.SquashLoanRacketBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament, continuous minutes and PLN grosze.
    public class B10614Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CutoffIncludesMidnightAndPreservesInputs()
        {
            var issues = new[] { ("b", 1430L, 500L), ("B", 1440L, 700L), ("c", 1441L, 300L) };
            var returns = new[] { ("b", 1440L, 120L), ("B", 1441L, 0L) };
            var before = Bond.Settle(Pallets, 1439, issues, returns);
            Assert.AreEqual(500L, before.Result.Value.RetainedGr);
            Assert.AreEqual(0L, before.Result.Value.ReleasedGr);
            var at = Bond.Settle(Pallets, 1440, issues, returns);
            Assert.AreEqual(CargoFit.Verdict.Compatible, at.Fit);
            Assert.AreEqual(Bond.Status.Settled, at.State);
            Assert.AreEqual(1200L, at.Result.Value.TotalGr);
            Assert.AreEqual(380L, at.Result.Value.ReleasedGr);
            Assert.AreEqual(820L, at.Result.Value.RetainedGr);
            Assert.AreEqual(at, Bond.Settle(Pallets, 1440, issues, returns));
            Assert.AreEqual(("b", 1430L, 500L), issues[0]);
            Assert.AreEqual(("B", 1441L, 0L), returns[1]);
        }

        [Test]
        public void RepairCannotConsumeAnotherBond()
        {
            var result = Bond.Settle(Pallets, 1, new[] { ("A", 0L, 200L), ("B", 0L, 800L) },
                new[] { ("B", 1L, 0L), ("A", 1L, long.MaxValue) }).Result.Value;
            Assert.AreEqual(200L, result.RetainedGr);
            Assert.AreEqual(800L, result.ReleasedGr);
            Assert.AreEqual(result.TotalGr, result.ReleasedGr + result.RetainedGr);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            var unknown = Bond.Settle(null, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Result);
            var blocked = Bond.Settle(CargoFit.Feature.None, -1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Bond.Status.Blocked, blocked.State);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void ImpossibleReturnsHaveNoSettlement()
        {
            var issues = new[] { ("A", 2L, 100L) };
            var twice = new[] { ("A", 2L, 0L), ("A", 3L, 20L) };
            Assert.AreEqual(Bond.Status.Settled, Bond.Settle(Pallets, 2, issues, twice).State);
            var duplicate = Bond.Settle(Pallets, 3, issues, twice);
            Assert.AreEqual(Bond.Status.Infeasible, duplicate.State);
            Assert.IsNull(duplicate.Result);
            Assert.AreEqual(Bond.Status.Infeasible,
                Bond.Settle(Pallets, 3, issues, new[] { ("A", 1L, 0L) }).State);
        }

        [Test]
        public void InvalidManifestOrEvent()
        {
            var issues = new[] { ("A", 0L, 1L) };
            var events = new[] { ("A", 2L, 0L) };
            const Bond.Status invalid = Bond.Status.InvalidData;
            Assert.AreEqual(invalid, Bond.Settle(Pallets, -1, issues, events).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, null, events).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, issues, null).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, new[] { (" ", 0L, 1L) }, events).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, new[] { issues[0], issues[0] }, events).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, new[] { ("A", 0L, -1L) }, events).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, issues, new[] { ("X", 1L, 0L) }).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, issues, new[] { ("A", 1L, -1L) }).State);
            Assert.AreEqual(invalid, Bond.Settle(Pallets, 2, issues, new[] { events[0], ("A", 1L, 0L) }).State);
        }

        [Test]
        public void TotalMustFitInLong()
        {
            var issues = new[] { ("A", 0L, long.MaxValue), ("B", 1L, 1L) };
            var events = new[] { ("A", 0L, 0L) };
            Assert.AreEqual(long.MaxValue, Bond.Settle(Pallets, 0, issues, events).Result.Value.ReleasedGr);
            var overflow = Bond.Settle(Pallets, 1, issues, events);
            Assert.AreEqual(Bond.Status.InvalidData, overflow.State);
            Assert.IsNull(overflow.Result);
        }
    }
}
