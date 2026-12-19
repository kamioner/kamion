using System;
using Game.Gameplay;
using NUnit.Framework;
using W = Game.Gameplay.CinemaSlot.Window;
using O = Game.Gameplay.CinemaSlot.Outcome;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic schedules in continuous minutes.
    public class B6510Tests
    {
        private static readonly W[] Empty = Array.Empty<W>();
        private static readonly W[] Hours = { new W("plac", 100, 200) };

        private static void Check(CinemaSlot.Result r, O? status, long? start = null,
            long? end = null, V cargo = V.Compatible)
        {
            Assert.AreEqual(cargo, r.Cargo);
            Assert.AreEqual(status, r.Status);
            Assert.AreEqual(start, r.Start);
            Assert.AreEqual(end, r.End);
        }

        [Test]
        public void BothThresholdsAndExactEdges()
        {
            var busy = new[] { new W("a", 150, 170) };
            Check(CinemaSlot.Find(F.Pallets, 110, 120, 30, Hours, busy), O.Scheduled, 120, 150);
            Check(CinemaSlot.Find(F.Pallets, 121, 120, 30, Hours, busy), O.Scheduled, 170, 200);
            Check(CinemaSlot.Find(F.Pallets, 121, 120, 31, Hours, busy), O.NoSlot);
        }

        [Test]
        public void MidnightAndAdjacentHours()
        {
            var hours = new[] { new W("b", 1440, 1490), new W("B", 1390, 1440) };
            Check(CinemaSlot.Find(F.Pallets | F.LooseBulk, 1400, 1395, 90, hours, Empty),
                O.Scheduled, 1400, 1490);
            Assert.AreEqual("b", hours[0].Id);
        }

        [Test]
        public void OverlapsRepeatWithoutMutation()
        {
            var busy = new[] { new W("c", 135, 160), new W("a", 90, 140), new W("b", 100, 115) };
            var copy = (W[])busy.Clone();
            for (int i = 0; i < 2; i++)
                Check(CinemaSlot.Find(F.Pallets, 0, 0, 10, Hours, busy), O.Scheduled, 160, 170);
            CollectionAssert.AreEqual(copy, busy);
        }

        [Test]
        public void ClosedGapAndSpanningBlock()
        {
            var hours = new[] { new W("a", 0, 10), new W("b", 20, 40) };
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 21, hours, Empty), O.NoSlot);
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 10, hours, new[] { new W("x", 5, 30) }),
                O.Scheduled, 30, 40);
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 1, Empty, Empty), O.NoSlot);
        }

        [Test]
        public void NoWraparound()
        {
            const long m = long.MaxValue;
            var hours = new[] { new W("x", m - 1, m) };
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 1, hours, Empty), O.Scheduled, m - 1, m);
            Check(CinemaSlot.Find(F.Pallets, 0, 0, m, hours, Empty), O.NoSlot);
        }

        [Test]
        public void CargoGatesOperation()
        {
            Check(CinemaSlot.Find(null, 0, 0, 1, Hours, Empty), null, cargo: V.Unknown);
            Check(CinemaSlot.Find((F)9, 0, 0, 1, Hours, Empty), null, cargo: V.Unknown);
            Check(CinemaSlot.Find(F.None, 0, 0, 1, Hours, Empty), null, cargo: V.Incompatible);
        }

        [Test]
        public void RejectInvalidDefinitionsEvenAfterValidSlot()
        {
            foreach (var bad in new[] { default(W), new W(" ", 1, 2), new W("x", -1, 2),
                new W("x", 1, 1), new W("x", 3, 2), new W("plac", 201, 202) })
                Check(CinemaSlot.Find(F.Pallets, 0, 0, 1, Hours, new[] { bad }), O.InvalidData);
            var duplicate = new[] { new W("x", 201, 202), new W("x", 203, 204) };
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 1, Hours, duplicate), O.InvalidData);
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 1, null, Empty), O.InvalidData);
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 1, Hours, null), O.InvalidData);
            Check(CinemaSlot.Find(F.Pallets, -1, 0, 1, Hours, Empty), O.InvalidData);
            Check(CinemaSlot.Find(F.Pallets, 0, -1, 1, Hours, Empty), O.InvalidData);
            Check(CinemaSlot.Find(F.Pallets, 0, 0, 0, Hours, Empty), O.InvalidData);
        }
    }
}
