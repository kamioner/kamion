using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassHarnessPeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny magazyn i harmonogram przeglądu.
    public class B10906Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PeaksIncludeUnusedSizesAndOnlyMissingUnits()
        {
            var stock = new[] { ("S", 4L), ("M", 3L), ("L", 0L) };
            var loans = new[]
            {
                new Loan("parade", "M", 1440, 1500, 4),
                new Loan("small", "S", 1430, 1450, 2),
                new Loan("practice", "M", 1420, 1445, 3)
            };
            var result = Calculate(Pallets, stock, loans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Rows.Count);
            Assert.AreEqual(("L", 0L, 0L), result.Rows[0]);
            Assert.AreEqual(("M", 7L, 4L), result.Rows[1]);
            Assert.AreEqual(("S", 2L, 0L), result.Rows[2]);
        }

        [Test]
        public void ReturnPrecedesIssueEvenAtCountLimit()
        {
            var result = Calculate(Pallets, new[] { ("M", 1L) }, new[]
            {
                new Loan("a", "M", 10, long.MaxValue, long.MaxValue),
                new Loan("z", "M", 0, 10, long.MaxValue)
            });
            Assert.AreEqual(("M", long.MaxValue, long.MaxValue - 1), result.Rows[0]);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Rows);
            var rejected = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Rows);
        }

        [Test]
        public void RejectsInvalidStockAndLoans()
        {
            var stock = new[] { ("M", 0L) };
            var valid = new Loan("x", "M", 0, 1, 1);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, null, new[] { valid }));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, stock, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { (" ", 0L) }, Array.Empty<Loan>()));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { ("M", -1L) }, Array.Empty<Loan>()));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, new[] { stock[0], stock[0] }, Array.Empty<Loan>()));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, stock, new[] { valid, valid }));
            foreach (var invalid in new[]
            {
                new Loan(" ", "M", 0, 1, 1),
                new Loan("x", "m", 0, 1, 1),
                new Loan("x", null, 0, 1, 1),
                new Loan("x", "M", -1, 1, 1),
                new Loan("x", "M", 1, 1, 1),
                new Loan("x", "M", 2, 1, 1),
                new Loan("x", "M", 0, 1, 0)
            })
                Assert.Throws<ArgumentException>(() => Calculate(Pallets, stock, new[] { invalid }));
        }

        [Test]
        public void RejectsOverlappingCountOverflow()
        {
            Assert.Throws<OverflowException>(() => Calculate(Pallets, new[] { ("M", 0L) }, new[]
            {
                new Loan("a", "M", 0, 2, long.MaxValue),
                new Loan("b", "M", 1, 3, 1)
            }));
        }

        [Test]
        public void RepeatsInOrdinalOrderWithoutSortingInputs()
        {
            var stock = new[] { ("m", 1L), ("M", 0L) };
            var loans = new[] { new Loan("z", "m", 2, 3, 1), new Loan("a", "M", 0, 3, 2) };
            var first = Calculate(Pallets, stock, loans);
            var second = Calculate(Pallets, stock, loans);
            Assert.AreEqual(("M", 2L, 2L), first.Rows[0]);
            Assert.AreEqual(("m", 1L, 0L), first.Rows[1]);
            Assert.AreEqual(first.Rows, second.Rows);
            Assert.AreEqual(("m", 1L), stock[0]);
            Assert.AreEqual("z", loans[0].Id);
        }
    }
}
