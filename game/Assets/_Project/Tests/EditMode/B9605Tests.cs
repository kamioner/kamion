using System;
using Game.Gameplay;
using NUnit.Framework;
using Loan = Game.Gameplay.ShuttleRacketLoan;
using R = Game.Gameplay.ShuttleRacketLoan.Reservation;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public sealed class B9605Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PeaksAreIndependentAndOrderedByOrdinalSize()
        {
            var result = Loan.Calculate(Pallets, new[] { ("s", 8L), ("Z", 4L), ("M", 0L) },
                new[] { new R("b", "Z", 1440, 1460, 5), new R("a", "Z", 1430, 1450, 3),
                        new R("c", "s", 1435, 1470, 6), new R("d", "Z", 1500, 1520, 7) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Rows.Count);
            Assert.AreEqual(("M", 0L, 0L), result.Rows[0]);
            Assert.AreEqual(("Z", 8L, 4L), result.Rows[1]);
            Assert.AreEqual(("s", 6L, 0L), result.Rows[2]);
        }

        [Test]
        public void ReturnPrecedesIssueEvenAtMaximumCount()
        {
            var result = Loan.Calculate(Pallets, new[] { ("S", long.MaxValue) },
                new[] { new R("a", "S", 10, long.MaxValue, long.MaxValue),
                        new R("z", "S", 0, 10, long.MaxValue) });
            Assert.AreEqual(("S", long.MaxValue, 0L), result.Rows[0]);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = Loan.Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var rejected = Loan.Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Rows);
        }

        [Test]
        public void RejectsInvalidStock()
        {
            var empty = Array.Empty<R>();
            Assert.Throws<ArgumentNullException>(() => Loan.Calculate(Pallets, null, empty));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, new[] { (" ", 0L) }, empty));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, new[] { ("S", -1L) }, empty));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, new[] { ("S", 1L), ("S", 2L) }, empty));
        }

        [Test]
        public void RejectsInvalidReservations()
        {
            var stock = new[] { ("S", 0L) };
            var r = new R("a", "S", 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Loan.Calculate(Pallets, stock, null));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, stock, new[] { r, r }));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, stock, new[] { new R("", "S", 0, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, stock, new[] { new R("a", "s", 0, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, stock, new[] { new R("a", "S", -1, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, stock, new[] { new R("a", "S", 1, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Loan.Calculate(Pallets, stock, new[] { new R("a", "S", 0, 1, 0) }));
        }

        [Test]
        public void RejectsOverflowOfConcurrentLoans()
        {
            var loans = new[] { new R("a", "S", 0, 2, long.MaxValue), new R("b", "S", 1, 2, 1) };
            Assert.Throws<OverflowException>(() => Loan.Calculate(Pallets, new[] { ("S", 0L) }, loans));
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var stock = new[] { ("Z", 0L), ("A", 2L) };
            var loans = new[] { new R("b", "Z", 2, 4, 3), new R("a", "Z", 0, 3, 1) };
            var originalStock = stock.Clone();
            var originalLoans = loans.Clone();
            var first = Loan.Calculate(Pallets, stock, loans);
            var second = Loan.Calculate(Pallets, stock, loans);
            Assert.AreEqual(("Z", 4L, 4L), first.Rows[1]);
            Assert.AreEqual(first.Rows, second.Rows);
            Assert.AreEqual(originalStock, stock);
            Assert.AreEqual(originalLoans, loans);
        }
    }
}
