using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.HoneyDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times and pallet counts are synthetic.
    public class B4105Tests
    {
        private const CargoFit.Feature P = CargoFit.Feature.Pallets;

        private static void Expect(Result result, Status status, int? start = null, int? end = null)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(start, result.Start);
            Assert.AreEqual(end, result.End);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Expect(FindEarliest(null, -1, -1, 0, 0, 0, null), Status.Unknown);
            Expect(FindEarliest((CargoFit.Feature)8, 0, 1, 1, 0, 1, null), Status.Unknown);
            Expect(FindEarliest(CargoFit.Feature.None, -1, -1, 0, 0, 0, null), Status.Incompatible);
        }

        [Test]
        public void CompatibleFinishesAtClosing()
        {
            Expect(FindEarliest(P | CargoFit.Feature.Refrigeration, 10, 21, 3, 2, 3,
                new Reservation[0]), Status.Scheduled, 10, 21);
        }

        [Test]
        public void OverlapsAndNestedBookingsLeaveExactGapWithoutReordering()
        {
            var rows = new[] {
                new Reservation("C", 31, 40), new Reservation("B", 8, 20),
                new Reservation("A", 8, 13), new Reservation("a", 12, 21),
                new Reservation("D", 14, 15), new Reservation("E", 21, 22)
            };
            var original = (Reservation[])rows.Clone();
            Expect(FindEarliest(P, 10, 60, 2, 1, 4, rows), Status.Scheduled, 22, 31);
            CollectionAssert.AreEqual(original, rows);
        }

        [Test]
        public void ShortGapSkippedAndOutsideBookingsIgnored()
        {
            var rows = new[] { new Reservation("A", 1, 10), new Reservation("B", 19, 25),
                new Reservation("C", 50, 60) };
            Expect(FindEarliest(P, 10, 35, 2, 0, 5, rows), Status.Scheduled, 25, 35);
            Expect(FindEarliest(P, 10, 34, 2, 0, 5, rows), Status.NoWindow);
            Expect(FindEarliest(P, 10, 19, 1, 0, 9, rows), Status.Scheduled, 10, 19);
        }

        [Test]
        public void LateArrivalHasNoWindow()
        {
            Expect(FindEarliest(P, 20, 20, 1, 0, 1, new Reservation[0]), Status.NoWindow);
            Expect(FindEarliest(P, 21, 20, 1, 0, 1, new Reservation[0]), Status.NoWindow);
        }

        [Test]
        public void InvalidReservationsEvenAfterAvailableGap()
        {
            Expect(FindEarliest(P, 0, 10, 1, 0, 1, null), Status.InvalidData);
            foreach (var bad in new[] { default(Reservation), new Reservation(" ", 2, 3),
                new Reservation("", 2, 3), new Reservation("A", 5, 6),
                new Reservation("B", -1, 1), new Reservation("B", 3, 3), new Reservation("B", 4, 3) })
                Expect(FindEarliest(P, 0, 10, 1, 0, 1, new[] { new Reservation("A", 2, 3), bad }),
                    Status.InvalidData);
        }

        [Test]
        public void InvalidServiceInputs()
        {
            var rows = new Reservation[0];
            Expect(FindEarliest(P, -1, 10, 1, 0, 1, rows), Status.InvalidData);
            Expect(FindEarliest(P, 0, -1, 1, 0, 1, rows), Status.InvalidData);
            Expect(FindEarliest(P, 0, 10, 0, 0, 1, rows), Status.InvalidData);
            Expect(FindEarliest(P, 0, 10, 1, -1, 1, rows), Status.InvalidData);
            Expect(FindEarliest(P, 0, 10, 1, 0, 0, rows), Status.InvalidData);
        }

        [Test]
        public void ArithmeticDoesNotWrap()
        {
            const int max = int.MaxValue;
            var rows = new Reservation[0];
            Expect(FindEarliest(P, 0, max, max, 0, max, rows), Status.InvalidData);
            Expect(FindEarliest(P, 0, max, 1, max, 1, rows), Status.InvalidData);
            Expect(FindEarliest(P, max - 1, max, 1, 0, 1, rows), Status.Scheduled, max - 1, max);
            Expect(FindEarliest(P, max - 1, max, 1, 0, 2, rows), Status.NoWindow);
        }
    }
}
