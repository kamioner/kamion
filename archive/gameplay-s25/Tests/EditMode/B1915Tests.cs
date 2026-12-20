using System;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;
using static Game.Gameplay.CrateMidnightReport;

namespace Game.Tests.EditMode
{
    public class B1915Tests
    {
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void ChecksDeclarationBeforeReadingBalances()
        {
            var unknown = Calculate(null, 0, null, null);
            var missing = Calculate(Feature.None, 0, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.AreEqual(Verdict.Incompatible, missing.Status);
            Assert.IsEmpty(unknown.Rows);
            Assert.IsEmpty(missing.Rows);
        }

        [Test]
        public void IncludesOpeningMidnightAndExcludesNextMidnightPerCompany()
        {
            var openings = new[] { ("a", 50L), ("A", 100L), ("B", -7L) };
            var events = new[] {
                ("A", 172800L, Kind.Deposit, 999L), ("A", 172799L, Kind.Deduction, 30L),
                ("A", 86400L, Kind.Deposit, 20L), ("a", 86399L, Kind.Payout, 999L),
                ("A", 86401L, Kind.Payout, 150L), ("a", 86401L, Kind.Deposit, 10L)
            };
            var result = Calculate(Pallets, 86400, openings, events);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(3, result.Rows.Count);
            var first = result.Rows[0];
            Assert.AreEqual(("A", 100L, 20L, 150L, 30L, -60L),
                (first.CompanyId, first.Opening, first.Deposits, first.Payouts, first.Deductions, first.Closing));
            Assert.AreEqual(("B", -7L), (result.Rows[1].CompanyId, result.Rows[1].Closing));
            Assert.AreEqual(("a", 60L), (result.Rows[2].CompanyId, result.Rows[2].Closing));
            Assert.AreEqual("a", openings[0].Item1);
            Assert.AreEqual(172800L, events[0].Item2);
        }

        [Test]
        public void ChecksTotalsAndFinalBalanceAfterCancellation()
        {
            var empty = Array.Empty<(string, long)>();
            var plus = ("x", 0L, Kind.Deposit, 1L);
            var minus = ("x", 1L, Kind.Payout, 1L);
            var max = new[] { ("x", long.MaxValue) };
            Assert.AreEqual(2L, Calculate(Pallets, 0, empty, new[] { plus, plus }).Rows[0].Closing);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, 0, max, new[] { plus, minus }).Rows[0].Closing);
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, max, new[] { plus }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, 0, empty,
                new[] { plus, ("x", 0L, Kind.Deposit, long.MaxValue) }));
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue / 86400 * 86400,
                empty, new[] { plus }));
        }

        [Test]
        public void RejectsInvalidInput()
        {
            var empty = Array.Empty<(string, long)>();
            var events = Array.Empty<(string, long, Kind, long)>();
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, new[] { ("x", 1L), ("x", 2L) }, events));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, empty, new[] { ("x", 0L, Kind.Payout, -1L) }));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 0, empty, new[] { (" ", 0L, Kind.Deposit, 1L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, empty, events));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 0, empty, new[] { ("x", 0L, (Kind)99, 1L) }));
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 0, empty, null));
        }
    }
}
