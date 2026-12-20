using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.IcefishPierDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional schedules in absolute simulation minutes.
    public class B10809Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private static readonly (string, long, long)[] Empty = Array.Empty<(string, long, long)>();

        [Test]
        public void EarliestGapAcrossMidnightIsRepeatableAndPreservesInputs()
        {
            var piers = new[] { ("B", 1460L, 1500L), ("A", 1400L, 1500L) };
            var busy = new[] { ("A", 1443L, 1445L), ("A", 1420L, 1441L),
                ("A", 1430L, 1435L), ("A", 1440L, 1444L) };
            var original = ((string, long, long)[])busy.Clone();
            var result = Select(Load, 1415, 10, piers, busy);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Assigned, result.Status);
            Assert.AreEqual(("A", 1445L, 30L), result.Slot);
            Assert.AreEqual(result, Select(Load, 1415, 10, piers, busy));
            CollectionAssert.AreEqual(original, busy);
            Assert.AreEqual("B", piers[0].Item1);
        }

        [Test]
        public void EndsExactlyAtReservationStart()
        {
            var result = Select(Load, 12, 8, new[] { ("P", 10L, 30L) }, new[] { ("P", 20L, 30L) });
            Assert.AreEqual(("P", 12L, 0L), result.Slot);
        }

        [Test]
        public void OrdinalTieAtOpeningAndClosingBoundary()
        {
            var piers = new[] { ("a", 10L, 20L), ("Z", 0L, 20L) };
            Assert.AreEqual(("Z", 10L, 8L), Select(Load, 2, 10, piers, new[] { ("Z", 0L, 10L) }).Slot);
        }

        [Test]
        public void NoContinuousGap()
        {
            var result = Select(Load, 0, 6, new[] { ("P", 0L, 12L) }, new[] { ("P", 5L, 7L) });
            Assert.AreEqual(Outcome.NoSlot, result.Status);
            Assert.IsNull(result.Slot);
            Assert.AreEqual(Outcome.NoSlot, Select(Load, 0, 1, Empty, Empty).Status);
        }

        [Test]
        public void InvalidSchedulesAndReferences()
        {
            var p = new[] { ("A", 0L, 20L) };
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, null, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, p, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, new[] { p[0], p[0] }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, new[] { (" ", 0L, 2L) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, new[] { ("A", 2L, 2L) }, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 1, p, new[] { ("A", 4L, 3L) }).Status);
            var missing = Select(Load, 0, 1, p, new[] { ("a", 1L, 3L) });
            Assert.AreEqual(Outcome.InvalidData, missing.Status);
            Assert.IsNull(missing.Slot);
        }

        [Test]
        public void TimeRangeAndOverflow()
        {
            const long end = long.MaxValue;
            var p = new[] { ("P", end - 2, end) };
            Assert.AreEqual(Outcome.InvalidData, Select(Load, -1, 1, p, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, 0, 0, p, Empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(Load, end, 1, p, Empty).Status);
            Assert.AreEqual(Outcome.NoSlot, Select(Load, 0, 3, p, Empty).Status);
            Assert.AreEqual(("P", end - 2, 0L), Select(Load, end - 2, 2, p, Empty).Slot);
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            var unknown = Select(null, -1, 0, null, null);
            var incompatible = Select(CargoFit.Feature.None, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.CargoBlocked, unknown.Status);
            Assert.AreEqual(Outcome.CargoBlocked, incompatible.Status);
            Assert.IsNull(unknown.Slot);
            Assert.IsNull(incompatible.Slot);
        }
    }
}
