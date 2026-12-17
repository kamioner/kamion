using System;
using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.RailShunt;

namespace Game.Tests.EditMode
{
    public class B2407Tests
    {
        // WORKING_VALUE: fictional yard schedule and boundary probes.
        [Test]
        public void FindsFirstGapAndDistinguishesRefusals()
        {
            var busy = new[]
            {
                new Reservation("D", 25, 38),
                new Reservation("B", 12, 20),
                new Reservation("A", 8, 15),
                new Reservation("C", 12, 16)
            };

            Check(null, 10, 40, 5, busy, Outcome.Unknown);
            Check(Feature.None, 10, 40, 5, busy, Outcome.Incompatible);
            Check(Feature.Pallets, 10, 40, 5, busy, Outcome.Scheduled, (20, 25));
            Check(Feature.Pallets, 10, 40, 6, busy, Outcome.NoGap);
            Check(Feature.Pallets, 10, 40, 0, busy, Outcome.InvalidInput);
            Check(Feature.Pallets, 10, 40, 5, new[] { new Reservation("X", 30, 30) }, Outcome.InvalidInput);
            Check(Feature.Pallets, 10, 40, 5, new[] { busy[0], busy[0] }, Outcome.InvalidInput);
            Check(Feature.Pallets, 10, 15, 5, new[] { new Reservation("X", 0, 10), new Reservation("Y", 15, 20) }, Outcome.Scheduled, (10, 15));
            Check(Feature.Pallets, 1, long.MaxValue, long.MaxValue, Array.Empty<Reservation>(), Outcome.NoGap);
            Check(Feature.Pallets, long.MaxValue - 1, long.MaxValue, 1, Array.Empty<Reservation>(), Outcome.Scheduled, (long.MaxValue - 1, long.MaxValue));
        }

        static void Check(Feature? declared, long detached, long closing, long duration,
            Reservation[] reservations, Outcome expected, (long Start, long End)? slot = null)
        {
            var result = RailShunt.Find(declared, detached, closing, duration, reservations);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(slot, result.Slot);
        }
    }
}
