using System;
using Game.Gameplay;
using NUnit.Framework;
using R = Game.Gameplay.DartsMarkerBoardPeak.Reservation;
using Board = Game.Gameplay.DartsMarkerBoardPeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional venue stock, bookings and simulation minutes.
    public class B11106Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, long)[] Stock = { ("S", 4), ("Z", 1), ("L", 3) };

        [Test]
        public void IndependentPeaksAreRepeatableWithoutReorderingInputs()
        {
            var bookings = new[] {
                new R("b", "L", 1440, 1460, 4), new R("s", "S", 1430, 1450, 2),
                new R("a", "L", 1435, 1445, 3), new R("c", "L", 1470, 1480, 5)
            };
            var original = (R[])bookings.Clone();
            var stock = ((string, long)[])Stock.Clone();
            var result = Board.Calculate(Pallets, stock, bookings);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("L", 7L, 4L), ("S", 2L, 0L), ("Z", 0L, 0L) }, result.Rows);
            CollectionAssert.AreEqual(result.Rows, Board.Calculate(Pallets, stock, bookings).Rows);
            CollectionAssert.AreEqual(original, bookings);
            CollectionAssert.AreEqual(Stock, stock);
        }

        [Test]
        public void ReturnBeforeIssueEvenWhenIssueIdSortsFirst()
        {
            var bookings = new[] { new R("a", "L", 10, 20, 3), new R("z", "L", 0, 10, 3) };
            Assert.AreEqual(("L", 3L, 0L), Board.Calculate(Pallets, Stock, bookings).Rows[0]);
        }

        [Test]
        public void VehicleGatePrecedesInputValidation()
        {
            var unknown = Board.Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var blocked = Board.Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Rows);
        }

        [Test]
        public void InvalidStockAndBookingsAreRejected()
        {
            var r = new R("a", "L", 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Board.Calculate(Pallets, null, new[] { r }));
            Assert.Throws<ArgumentNullException>(() => Board.Calculate(Pallets, Stock, null));
            Assert.Throws<ArgumentException>(() => Board.Calculate(Pallets, new[] { ("L", -1L) }, new[] { r }));
            Assert.Throws<ArgumentException>(() => Board.Calculate(Pallets, new[] { ("L", 1L), ("L", 0L) }, new[] { r }));
            Assert.Throws<ArgumentException>(() => Board.Calculate(Pallets, Stock, new[] { r, r }));
            foreach (var bad in new[] {
                new R(" ", "L", 0, 1, 1), new R("a", "l", 0, 1, 1), new R("a", "L", -1, 1, 1),
                new R("a", "L", 1, 1, 1), new R("a", "L", 2, 1, 1), new R("a", "L", 0, 1, 0)
            })
                Assert.Throws<ArgumentException>(() => Board.Calculate(Pallets, Stock, new[] { bad }));
        }

        [Test]
        public void OverflowDependsOnConcurrentUseOnly()
        {
            var stock = new[] { ("L", 0L) };
            var full = new R("z", "L", 0, 10, long.MaxValue);
            var next = new R("a", "L", 10, long.MaxValue, 1);
            var overlap = new R("b", "L", 9, 11, 1);
            Assert.AreEqual(("L", long.MaxValue, long.MaxValue), Board.Calculate(Pallets, stock, new[] { full, next }).Rows[0]);
            Assert.Throws<OverflowException>(() => Board.Calculate(Pallets, stock, new[] { full, overlap }));
        }
    }
}
