using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryDockSlot;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample IDs and simulation minutes are fictional.
    public class B6811Tests
    {
        private const F Required = F.Refrigeration | F.Pallets;

        private static Dock Ramp(string id, long from, long to, params Interval[] busy) =>
            new Dock(id, new[] { "P" }, new[] { new Interval(from, to) }, busy);

        [Test]
        public void ExactGapAfterMergedBookingsWins()
        {
            var busy = new[] { new Interval(30, 40), new Interval(5, 18),
                new Interval(8, 10), new Interval(15, 20) };
            var wrong = new Dock("A", new[] { "p" }, new[] { new Interval(0, 60) }, new Interval[0]);
            var docks = new[] { wrong, Ramp("B", 21, 60), Ramp("C", 0, 60, busy) };
            for (int i = 0; i < 2; i++)
            {
                var result = Find(Required, "P", 4, 10, docks);
                Assert.AreEqual(Outcome.Found, result.Status);
                Assert.IsEmpty(result.Missing);
                var slot = result.Booking.Value;
                Assert.AreEqual("C", slot.DockId);
                Assert.AreEqual(20, slot.StartMinute);
                Assert.AreEqual(30, slot.EndMinute);
                Assert.AreEqual(16, slot.WaitMinutes);
                Assert.AreEqual(30, busy[0].FromMinute);
                Assert.AreSame(wrong, docks[0]);
            }
            Assert.AreEqual(Outcome.Infeasible, Find(Required, "P", 4, 10, new[] { wrong }).Status);
        }

        [Test]
        public void OrdinalTieAndExactCloseAcrossMidnight()
        {
            var lower = Ramp("a", 1430, 1450);
            var upper = Ramp("Z", 1435, 1445, new Interval(1430, 1435));
            foreach (var docks in new[] { new[] { lower, upper }, new[] { upper, lower } })
            {
                var slot = Find(Required | F.LooseBulk, "P", 1435, 10, docks).Booking.Value;
                Assert.AreEqual("Z", slot.DockId);
                Assert.AreEqual(0, slot.WaitMinutes);
                Assert.AreEqual(1445, slot.EndMinute);
            }
        }

        [Test]
        public void ReservationSpansBreakAndAdjacentShifts()
        {
            var dock = new Dock("R", new[] { "Q", "P" },
                new[] { new Interval(30, 35), new Interval(0, 20), new Interval(35, 40) },
                new[] { new Interval(4, 32) });
            var docks = new[] { dock };
            Assert.AreEqual(32, Find(Required, "P", 0, 8, docks).Booking.Value.StartMinute);
            var tooLong = Find(Required, "P", 0, 9, docks);
            Assert.AreEqual(Outcome.Infeasible, tooLong.Status);
            Assert.IsNull(tooLong.Booking);
            Assert.AreEqual(Outcome.Infeasible, Find(Required, "P", 40, 1, docks).Status);
        }

        [Test]
        public void NoCombiningDisconnectedMinutes()
        {
            var dock = Ramp("R", 0, 20, new Interval(9, 10), new Interval(10, 11));
            Assert.AreEqual(Outcome.Infeasible, Find(Required, "P", 0, 10, new[] { dock }).Status);
            Assert.AreEqual(Outcome.Infeasible, Find(Required, "P", 0, 1, new Dock[0]).Status);
        }

        [Test]
        public void TimeLimits()
        {
            const long end = long.MaxValue;
            var docks = new[] { Ramp("R", end - 5, end) };
            Assert.AreEqual(end, Find(Required, "P", 0, 5, docks).Booking.Value.EndMinute);
            Assert.AreEqual(Outcome.Infeasible, Find(Required, "P", 0, 6, docks).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Required, "P", end - 4, 5, docks).Status);
        }

        [Test]
        public void RejectMalformedCourseEvenAfterValidCandidate()
        {
            var good = Ramp("R", 0, 20);
            foreach (var bad in new[] { null, good, Ramp(" ", 0, 5), Ramp("B", -1, 5),
                Ramp("B", 2, 2), Ramp("B", 0, 5, new Interval(4, 3)),
                new Dock("B", new[] { "" }, good.Hours, good.Reservations),
                new Dock("B", good.PalletIds, good.Hours, null) })
            {
                var result = Find(Required, "P", 0, 1, new[] { good, bad });
                Assert.AreEqual(Outcome.InvalidInput, result.Status);
                Assert.IsNull(result.Booking);
            }
            var docks = new[] { good };
            Assert.AreEqual(Outcome.InvalidInput, Find(Required, " P", 0, 1, docks).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Required, "P", -1, 1, docks).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Required, "P", 0, 0, docks).Status);
            Assert.AreEqual(Outcome.InvalidInput, Find(Required, "P", 0, 1, null).Status);
        }

        [Test]
        public void CargoFitPrecedesScheduling()
        {
            CheckFit(null, Outcome.Unknown);
            CheckFit((F)8, Outcome.Unknown);
            CheckFit(F.Pallets, Outcome.Incompatible, F.Refrigeration);
            CheckFit(F.Refrigeration, Outcome.Incompatible, F.Pallets);
            CheckFit(F.None, Outcome.Incompatible, F.Pallets, F.Refrigeration);
        }

        private static void CheckFit(F? declared, Outcome expected, params F[] missing)
        {
            var result = Find(declared, "P", 0, 1, null);
            Assert.AreEqual(expected, result.Status);
            CollectionAssert.AreEqual(missing, result.Missing);
            Assert.IsNull(result.Booking);
        }
    }
}
