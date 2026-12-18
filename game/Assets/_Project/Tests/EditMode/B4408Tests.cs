using NUnit.Framework;
using Game.Gameplay;
using R = Game.Gameplay.CeramicRamp.Reservation;
using S = Game.Gameplay.CeramicRamp.Status;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic simulation minutes and reservation IDs.
    public class B4408Tests
    {
        private static void Check((S Status, long? StartMinute, long? WaitMinutes) result,
            S status, long? start = null, long? wait = null)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(start, result.StartMinute);
            Assert.AreEqual(wait, result.WaitMinutes);
        }

        [Test]
        public void MergesUnsortedNestedAndTouchingReservationsWithoutReorderingInput()
        {
            var busy = new[] { new R("b", 20, 40), new R("a", 9, 30),
                new R("c", 21, 22), new R("d", 40, 45), new R("e", 55, 80) };
            var original = (R[])busy.Clone();
            Check(CeramicRamp.Find(F.Pallets, 12, 10, 70, 3, 7, busy), S.Found, 45, 33);
            CollectionAssert.AreEqual(original, busy);
        }

        [Test]
        public void EndsExactlyAtNextBooking()
        {
            Check(CeramicRamp.Find(F.Pallets, 5, 10, 60, 3, 7, new[] { new R("a", 20, 60) }),
                S.Found, 10, 5);
        }

        [Test]
        public void PreparationCannotBeSplitFromUnloading()
        {
            Check(CeramicRamp.Find(F.Pallets, 10, 10, 40, 3, 7, new[] { new R("a", 19, 30) }),
                S.Found, 30, 20);
        }

        [Test]
        public void IgnoresOutsideAndRepeatedIntervalsWithDistinctIds()
        {
            var busy = new[] { new R("a", 5, 15), new R("A", 5, 15),
                new R("b", 0, 10), new R("c", 25, 30) };
            Check(CeramicRamp.Find(F.Pallets | F.Refrigeration, 10, 10, 25, 0, 10, busy),
                S.Found, 15, 5);
        }

        [Test]
        public void UnknownBeforeValidation()
        {
            Check(CeramicRamp.Find(null, -1, 0, 0, long.MaxValue, 1, null), S.Unknown);
        }

        [Test]
        public void IncompatibleBeforeValidation()
        {
            Check(CeramicRamp.Find(F.None, -1, 0, 0, long.MaxValue, 1, null), S.Incompatible);
        }

        [Test]
        public void RejectsDuplicateEvenAfterSufficientGap()
        {
            Check(CeramicRamp.Find(F.Pallets, 0, 0, 20, 0, 1,
                new[] { new R("a", 10, 12), new R("a", 30, 40) }), S.InvalidData);
        }

        [TestCase(null, 1, 2)]
        [TestCase("", 1, 2)]
        [TestCase(" ", 1, 2)]
        [TestCase("a", -1, 2)]
        [TestCase("a", 2, 2)]
        [TestCase("a", 3, 2)]
        public void InvalidReservation(string id, int start, int end)
        {
            Check(CeramicRamp.Find(F.Pallets, 0, 0, 20, 0, 1, new[] { new R(id, start, end) }),
                S.InvalidData);
        }

        [Test]
        public void MissingSchedule()
        {
            Check(CeramicRamp.Find(F.Pallets, 0, 0, 20, 0, 1, null), S.InvalidData);
        }

        [TestCase(-1L, 0L, 10L, 0L, 1L, S.InvalidData)]
        [TestCase(0L, -1L, 10L, 0L, 1L, S.InvalidData)]
        [TestCase(0L, 10L, 10L, 0L, 1L, S.InvalidData)]
        [TestCase(0L, 0L, 10L, -1L, 1L, S.InvalidData)]
        [TestCase(0L, 0L, 10L, 0L, 0L, S.InvalidData)]
        [TestCase(0L, 0L, 10L, long.MaxValue, 1L, S.InvalidData)]
        [TestCase(10L, 0L, 10L, 0L, 1L, S.NoSlot)]
        [TestCase(long.MaxValue - 1, 0L, long.MaxValue, 1L, 1L, S.NoSlot)]
        public void EmptySchedule(long arrival, long open, long close, long prep, long unload, S expected)
        {
            Check(CeramicRamp.Find(F.Pallets, arrival, open, close, prep, unload, new R[0]), expected);
        }

        [Test]
        public void ExactCloseAtLongLimit()
        {
            Check(CeramicRamp.Find(F.Pallets, long.MaxValue - 2, 0, long.MaxValue, 1, 1, new R[0]),
                S.Found, long.MaxValue - 2, 0);
        }

        [Test]
        public void FragmentedFreeTimeIsInsufficient()
        {
            Check(CeramicRamp.Find(F.Pallets, 0, 0, 20, 2, 8, new[] { new R("a", 9, 11) }), S.NoSlot);
        }
    }
}
