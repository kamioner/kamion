using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BirdingPierDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional simulation minutes.
    public class B10709Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly (string, long, long)[] Empty = Array.Empty<(string, long, long)>();

        [Test]
        public void EarliestGapAcrossOverlappingBookingsIsRepeatable()
        {
            var piers = new[] { ("B", 100L, 180L), ("A", 134L, 200L) };
            var busy = new[] { ("B", 120L, 130L), ("B", 110L, 125L), ("B", 145L, 160L) };
            var result = Select(Pallets, 105, 12, piers, busy);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(("B", 25L), result.Choice.Value);
            Assert.AreEqual(result, Select(Pallets, 105, 12, piers, busy));
            Assert.AreEqual(("B", 120L, 130L), busy[0]);
            Assert.AreEqual(("B", 100L, 180L), piers[0]);
        }

        [Test]
        public void ServiceTouchesBothBookingsAcrossMidnight()
        {
            var piers = new[] { ("P", 1400L, 1500L) };
            var busy = new[] { ("P", 1400L, 1435L), ("P", 1445L, 1500L) };
            Assert.AreEqual(("P", 0L), Select(Pallets, 1435, 10, piers, busy).Choice.Value);
            var refused = Select(Pallets, 1435, 11, piers, busy);
            Assert.AreEqual(Outcome.Unavailable, refused.Status);
            Assert.IsNull(refused.Choice);
        }

        [Test]
        public void OrdinalTieAtClosingTime()
        {
            var piers = new[] { ("a", 12L, 20L), ("Z", 12L, 20L) };
            Assert.AreEqual(("Z", 2L), Select(Pallets, 10, 8, piers, Empty).Choice.Value);
        }

        [Test]
        public void CargoVerdictPrecedesScheduleValidation()
        {
            var unknown = Select(null, 0, 1, null, null);
            var incompatible = Select(CargoFit.Feature.None, 0, 1, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, unknown.Status);
            Assert.AreEqual(Outcome.CargoBlocked, incompatible.Status);
            Assert.IsNull(unknown.Choice);
            Assert.IsNull(incompatible.Choice);
        }

        [Test]
        public void RejectsMalformedSchedule()
        {
            var pier = new[] { ("P", 0L, 20L) };
            var invalid = Select(Pallets, 0, 1, pier, new[] { ("X", 1L, 2L) });
            Assert.AreEqual(Outcome.InvalidData, invalid.Status);
            Assert.IsNull(invalid.Choice);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 1, new[] { pier[0], pier[0] }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 1, new[] { (" ", 0L, 1L) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 1, new[] { ("P", 2L, 1L) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 1, pier, new[] { ("P", 2L, 2L) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, -1, 1, pier, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 0, pier, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Pallets, 0, 1, null, Empty).Status);
        }

        [Test]
        public void NoWrapAtMaximumMinute()
        {
            var pier = new[] { ("P", 0L, long.MaxValue) };
            Assert.AreEqual(("P", 0L), Select(Pallets, long.MaxValue - 1, 1, pier, Empty).Choice.Value);
            Assert.AreEqual(Outcome.Unavailable, Select(Pallets, long.MaxValue - 1, 2, pier, Empty).Status);
        }
    }
}
