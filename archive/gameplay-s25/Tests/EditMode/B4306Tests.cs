using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageFreightBay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes and reservation IDs.
    public class B4306Tests
    {
        const CargoFit.Feature P = CargoFit.Feature.Pallets;

        static void Expect(Result result, Status status, long? start = null, long? end = null)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(start, result.StartMinute);
            Assert.AreEqual(end, result.EndMinute);
        }

        [Test]
        public void UnsortedOverlapsAndClippedEdgesLeaveExactGap()
        {
            var bookings = new[]
            {
                new Reservation("Z", 50, 90), new Reservation("a", 16, 30),
                new Reservation("B", 0, 20), new Reservation("A", 16, 22),
                new Reservation("C", 30, 35), new Reservation("D", 16, 30)
            };
            var original = (Reservation[])bookings.Clone();
            Expect(FindEarliest(P | CargoFit.Feature.Refrigeration, 10, 70, 5, 15, bookings),
                Status.Available, 35, 50);
            for (int i = 0; i < original.Length; i++)
                Assert.AreEqual(original[i], bookings[i]);
        }

        [Test]
        public void FirstGapBeginsAtArrival()
        {
            Expect(FindEarliest(P, 10, 60, 19, 5, new[]
            {
                new Reservation("old", 0, 10), new Reservation("next", 25, 30),
                new Reservation("later", 60, 70)
            }), Status.Available, 19, 24);
        }

        [Test]
        public void EmptyWindowScheduleAllowsEntireWindow()
        {
            Expect(FindEarliest(P, 10, 20, 0, 10, new Reservation[0]), Status.Available, 10, 20);
        }

        [Test]
        public void SeparateShortGapsCannotBeCombined()
        {
            Expect(FindEarliest(P, 0, 30, 6, 10, new[]
            {
                new Reservation("x", 15, 21)
            }), Status.NoSlot);
        }

        [Test]
        public void ArrivalAtClosingIsTooLate()
        {
            Expect(FindEarliest(P, 1, 10, 10, 1, new Reservation[0]), Status.NoSlot);
        }

        [Test]
        public void MaximumMinuteDoesNotWrap()
        {
            const long max = long.MaxValue;
            var busy = new[] { new Reservation("x", 0, max - 3) };
            Expect(FindEarliest(P, 0, max, 1, 3, busy), Status.Available, max - 3, max);
            Expect(FindEarliest(P, 0, max, 1, 4, busy), Status.NoSlot);
        }

        [Test]
        public void MissingOrUnknownDeclarationSkipsValidation()
        {
            Expect(FindEarliest(null, -1, 0, -1, 0, null), Status.Unknown);
            Expect(FindEarliest((CargoFit.Feature)9, -1, 0, -1, 0, null), Status.Unknown);
        }

        [Test]
        public void ExplicitlyMissingPalletsSkipsValidation()
        {
            Expect(FindEarliest(CargoFit.Feature.None, -1, 0, -1, 0, null), Status.Incompatible);
        }

        [Test]
        public void RejectsInvalidRequest()
        {
            var empty = new Reservation[0];
            Expect(FindEarliest(P, -1, 1, 0, 1, empty), Status.InvalidData);
            Expect(FindEarliest(P, 1, 1, 0, 1, empty), Status.InvalidData);
            Expect(FindEarliest(P, 2, 1, 0, 1, empty), Status.InvalidData);
            Expect(FindEarliest(P, 0, 1, -1, 1, empty), Status.InvalidData);
            Expect(FindEarliest(P, 0, 1, 0, 0, empty), Status.InvalidData);
            Expect(FindEarliest(P, 0, 1, 0, -1, empty), Status.InvalidData);
            Expect(FindEarliest(P, 0, 1, 0, 1, null), Status.InvalidData);
        }

        [Test]
        public void ChecksAllDefinitionsEvenOutsideWindow()
        {
            foreach (var bad in new[]
            {
                new Reservation(null, 30, 40), new Reservation("", 30, 40),
                new Reservation(" ", 30, 40), new Reservation("x", 30, 40),
                new Reservation("y", -1, 1), new Reservation("y", 30, 30),
                new Reservation("y", 40, 30)
            })
                Expect(FindEarliest(P, 0, 20, 0, 1, new[] { new Reservation("x", 5, 6), bad }),
                    Status.InvalidData);
        }
    }
}
