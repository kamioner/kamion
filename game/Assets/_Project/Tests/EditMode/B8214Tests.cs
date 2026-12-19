using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BerryCrateDeposit;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample prices, identifiers and simulation minutes.
    public sealed class B8214Tests
    {
        private const Feature Ready = Feature.Pallets | Feature.Refrigeration;
        private static readonly Deposit A = new Deposit("A", 125, 10, 1440);

        [Test]
        public void HistoricalRatesAndExclusiveScanCategories()
        {
            var paid = new[] { A, new Deposit("B", 220, 20, 1440), new Deposit("C", 300, 30, 1440) };
            var scans = new[]
            {
                new Scan("f", "A", 40), new Scan("F", "a", 40), new Scan("F", "A", 1440),
                new Scan("F", "A", 1441), new Scan("F", "B", 1441), new Scan("F", "B", 1441)
            };
            var answer = Settle(Ready, "F", paid, scans);
            Assert.AreEqual(Verdict.Compatible, answer.Fit);
            Assert.AreEqual(Status.Settled, answer.State);
            var report = answer.Result;
            Assert.AreEqual(125L, report.ReleasedGrosze);
            Assert.AreEqual(520L, report.RetainedGrosze);
            Assert.AreEqual(2, report.ForeignCount);
            Assert.AreEqual(2, report.DuplicateCount);
            Assert.AreEqual(1, report.LateCount);
            CollectionAssert.AreEqual(new[] { Outcome.Foreign, Outcome.Foreign, Outcome.Released,
                Outcome.Duplicate, Outcome.Late, Outcome.Duplicate }, report.Outcomes);
        }

        [Test]
        public void MissingReturnKeepsFullDeposit()
        {
            var report = Settle(Ready, "F", new[] { A }, new Scan[0]).Result;
            Assert.AreEqual(0L, report.ReleasedGrosze);
            Assert.AreEqual(125L, report.RetainedGrosze);
        }

        [Test]
        public void ReplayPreservesInputsAndExactMaximum()
        {
            var paid = new[] { new Deposit("Z", long.MaxValue - 125, 0, 1440), A };
            var scans = new[] { new Scan("F", "Z", 10), new Scan("F", "A", 10) };
            var originalPaid = (Deposit[])paid.Clone();
            var originalScans = (Scan[])scans.Clone();
            var first = Settle(Ready, "F", paid, scans).Result;
            var second = Settle(Ready, "F", paid, scans).Result;
            Assert.AreEqual(long.MaxValue, first.ReleasedGrosze);
            Assert.AreEqual(first.ReleasedGrosze, second.ReleasedGrosze);
            CollectionAssert.AreEqual(first.Outcomes, second.Outcomes);
            CollectionAssert.AreEqual(originalPaid, paid);
            CollectionAssert.AreEqual(originalScans, scans);
        }

        [TestCase(-1, Verdict.Unknown)]
        [TestCase(8, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        [TestCase(1, Verdict.Incompatible)]
        [TestCase(2, Verdict.Incompatible)]
        public void FitPrecedesValidation(int flags, Verdict expected)
        {
            var answer = Settle(flags < 0 ? (Feature?)null : (Feature)flags, null, null, null);
            Assert.AreEqual(expected, answer.Fit);
            Assert.IsNull(answer.State);
            Assert.IsNull(answer.Result);
        }

        [Test]
        public void BeforePaymentIsInfeasible()
        {
            var answer = Settle(Ready, "F", new[] { A }, new[] { new Scan("F", "A", 9) });
            Assert.AreEqual(Status.Infeasible, answer.State);
            Assert.IsNull(answer.Result);
        }

        [Test]
        public void InvalidDefinitionsAndLogsNeverYieldPartialMoney()
        {
            void Invalid(string company, Deposit[] paid, params Scan[] scans)
            {
                var answer = Settle(Ready, company, paid, scans);
                Assert.AreEqual(Status.InvalidData, answer.State);
                Assert.IsNull(answer.Result);
            }

            var one = new[] { A };
            Invalid(" ", one);
            Invalid("F", null);
            Invalid("F", one, null);
            Invalid("F", new[] { A, A });
            Invalid("F", new[] { new Deposit(null, 1, 0, 0) });
            Invalid("F", new[] { new Deposit("B", 0, 0, 0) });
            Invalid("F", new[] { new Deposit("B", 1, -1, 0) });
            Invalid("F", new[] { new Deposit("B", 1, 2, 1) });
            Invalid("F", new[] { A, new Deposit("B", long.MaxValue, 0, 1) });
            Invalid("F", one, new Scan("F", "A", -1));
            Invalid("F", one, new Scan(null, "A", 10));
            Invalid("F", one, new Scan("F", " ", 10));
            Invalid("F", one, new Scan("F", "A", 11), new Scan("F", "A", 10));
        }
    }
}
