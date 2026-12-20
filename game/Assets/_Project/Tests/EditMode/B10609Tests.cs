using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.SquashClubDockSlot;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional simulation minutes across midnight.
    public class B10609Tests
    {
        private const Feature P = Feature.Pallets;
        private static readonly (string, long, long)[] Empty = Array.Empty<(string, long, long)>();
        private static readonly (string, long, long)[] Dock = { ("A", 1400, 1500) };

        [Test]
        public void EarliestGapIsRepeatableAndPreservesInputs()
        {
            var docks = new[] { ("B", 1460L, 1500L), ("A", 1400L, 1500L) };
            var busy = new[] { ("A", 1440L, 1450L), ("A", 1420L, 1445L), ("A", 1425L, 1430L) };
            var original = busy.Clone();
            var result = Find(P, 1430, 20, docks, busy);
            Assert.That(result.Verdict, Is.EqualTo(Verdict.Compatible));
            Assert.That(result.Status, Is.EqualTo(Outcome.Found));
            Assert.That(result.Slot, Is.EqualTo(("A", 20L)));
            Assert.That(Find(P, 1430, 20, docks, busy), Is.EqualTo(result));
            Assert.That(busy, Is.EqualTo(original));
            Assert.That(docks[0].Item1, Is.EqualTo("B"));
        }

        [Test]
        public void EndsExactlyAtReservationStart()
        {
            var busy = new[] { ("A", 1440L, 1500L) };
            Assert.That(Find(P, 1420, 20, Dock, busy).Slot, Is.EqualTo(("A", 0L)));
        }

        [Test]
        public void StartsAtReservationEndAndFinishesAtClose()
        {
            var busy = new[] { ("A", 1390L, 1480L) };
            Assert.That(Find(P, 1420, 20, Dock, busy).Slot, Is.EqualTo(("A", 60L)));
        }

        [Test]
        public void OrdinalTieBeforeOpening()
        {
            var docks = new[] { ("a", 1400L, 1500L), ("Z", 1400L, 1500L) };
            Assert.That(Find(P, 1390, 20, docks, Empty).Slot, Is.EqualTo(("Z", 10L)));
        }

        [Test]
        public void OneMinuteShort()
        {
            var result = Find(P, 1421, 20, Dock, new[] { ("A", 1440L, 1500L) });
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSlot));
            Assert.That(result.Slot, Is.Null);
        }

        [Test]
        public void CargoCheckedFirst()
        {
            var unknown = Find(null, 0, 1, null, null);
            var denied = Find(Feature.None, 0, 1, Dock, Empty);
            Assert.That(unknown.Verdict, Is.EqualTo(Verdict.Unknown));
            Assert.That(unknown.Slot, Is.Null);
            Assert.That(denied.Verdict, Is.EqualTo(Verdict.Incompatible));
            Assert.That(denied.Slot, Is.Null);
        }

        [Test]
        public void RejectsMalformedSchedule()
        {
            Assert.That(Find(P, 0, 1, null, Empty).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(P, 0, 1, new[] { Dock[0], Dock[0] }, Empty).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(P, 0, 1, new[] { (" ", 0L, 1L) }, Empty).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(P, 0, 1, Dock, new[] { ("a", 0L, 1L) }).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(P, 0, 1, Dock, new[] { ("A", 1L, 1L) }).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(P, 0, 0, Dock, Empty).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void ChecksOverflowAndLateOpening()
        {
            var late = new[] { ("A", long.MaxValue - 1, long.MaxValue) };
            Assert.That(Find(P, long.MaxValue, 1, late, Empty).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Find(P, 0, 2, late, Empty).Status, Is.EqualTo(Outcome.NoSlot));
            Assert.That(Find(P, 0, 1, late, Empty).Slot, Is.EqualTo(("A", long.MaxValue - 1)));
        }
    }
}
