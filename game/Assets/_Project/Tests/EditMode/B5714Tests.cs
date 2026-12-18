using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneCoreCredit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic companies, exchanges, minutes and deposits in grosze.
    public class B5714Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Exchange A = new Exchange("A", "X", 1440, 7500);
        private static readonly Receipt OnTime = new Receipt("F", "A", "X", 1440);

        [Test]
        public void AcrossMidnightCreditsBothIncludingDeadline()
        {
            var issued = new[] { A, new Exchange("B", "Y", 1441, 2000) };
            var before = Settle(Pallets, "F", issued, new Receipt[0]).Settlement;
            Assert.IsTrue(before.CreditGrosze == 0);
            Assert.IsTrue(before.OutstandingIds.SequenceEqual(new[] { "A", "B" }));
            var after = Settle(Pallets | CargoFit.Feature.Refrigeration, "F", issued,
                new[] { new Receipt("F", "B", "Y", 1439), OnTime });
            Assert.IsTrue(after.Fit == CargoFit.Verdict.Compatible);
            Assert.IsTrue(after.Settlement.Status == Outcome.Complete);
            Assert.IsTrue(after.Settlement.CreditGrosze == 9500);
            Assert.IsTrue(after.Settlement.OutstandingIds.Count == 0);
        }

        [Test]
        public void OnlyFirstValidAttemptConsumesExchange()
        {
            var result = Settle(Pallets, "F", new[] { A }, new[] {
                new Receipt("f", "A", "X", 1438), new Receipt("F", "A", "x", 1439),
                new Receipt("F", "a", "X", 1439), OnTime, OnTime }).Settlement;
            Assert.IsTrue(result.Status == Outcome.Infeasible);
            Assert.IsTrue(result.Decisions.SequenceEqual(new[] { Decision.ForeignCompany,
                Decision.WrongType, Decision.UnknownExchange, Decision.Credited, Decision.AlreadyCredited }));
            Assert.IsTrue(result.CreditGrosze == 7500);
            Assert.IsTrue(result.OutstandingIds.Count == 0);
        }

        [Test]
        public void MinuteLateLeavesOrdinalListAndReplayPreservesInputs()
        {
            var issued = new[] { new Exchange("a", "X", 1440, 1), A };
            var receipts = new[] { new Receipt("F", "A", "X", 1441), new Receipt("G", "a", "X", 1441) };
            var originalIssues = issued.ToArray();
            var originalReceipts = receipts.ToArray();
            for (int i = 0; i < 2; i++)
            {
                var result = Settle(Pallets, "F", issued, receipts).Settlement;
                Assert.IsTrue(result.Status == Outcome.Infeasible);
                Assert.IsTrue(result.CreditGrosze == 0);
                Assert.IsTrue(result.Decisions.SequenceEqual(new[] { Decision.Late, Decision.ForeignCompany }));
                Assert.IsTrue(result.OutstandingIds.SequenceEqual(new[] { "A", "a" }));
                Assert.IsTrue(issued.SequenceEqual(originalIssues));
                Assert.IsTrue(receipts.SequenceEqual(originalReceipts));
            }
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8, CargoFit.Feature.None })
            {
                var value = Settle(feature, null, null, null);
                Assert.IsTrue(value.Settlement == null);
                Assert.IsTrue(value.Fit == (feature == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown));
            }
        }

        private static void Invalid(Result value)
        {
            Assert.IsTrue(value.Status == Outcome.InvalidData);
            Assert.IsTrue(value.CreditGrosze == null);
            Assert.IsTrue(value.Decisions == null && value.OutstandingIds == null);
        }

        [Test]
        public void InvalidDefinitionsAndMissingInputs()
        {
            var receipts = new[] { OnTime };
            Invalid(Settle(Pallets, " ", new[] { A }, receipts).Settlement);
            Invalid(Settle(Pallets, "F", null, receipts).Settlement);
            Invalid(Settle(Pallets, "F", new[] { A }, null).Settlement);
            foreach (var bad in new[] { A, new Exchange(null, "X", 0, 1), new Exchange("B", " ", 0, 1),
                new Exchange("B", "X", -1, 1), new Exchange("B", "X", 0, -1) })
                Invalid(Settle(Pallets, "F", new[] { A, bad }, receipts).Settlement);
        }

        [Test]
        public void InvalidReceiptDiscardsPartialCredit()
        {
            foreach (var bad in new[] { new Receipt(null, "A", "X", 0), new Receipt("F", "", "X", 0),
                new Receipt("F", "A", " ", 0), new Receipt("F", "A", "X", -1) })
                Invalid(Settle(Pallets, "F", new[] { A }, new[] { OnTime, bad }).Settlement);
        }

        [Test]
        public void MaxDeadlineAndCreditAreInclusiveButSumCannotWrap()
        {
            var issued = new[] { new Exchange("B", "Y", long.MaxValue, long.MaxValue), A };
            var last = new Receipt("F", "B", "Y", long.MaxValue);
            Assert.IsTrue(Settle(Pallets, "F", issued, new[] { last }).Settlement.CreditGrosze == long.MaxValue);
            Invalid(Settle(Pallets, "F", issued, new[] { OnTime, last }).Settlement);
        }
    }
}
