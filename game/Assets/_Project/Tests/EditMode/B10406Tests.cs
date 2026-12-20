using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PetanqueRakePeak;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tournament data.
    public class B10406Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly (string, long)[] Stock = { ("b", 6), ("Z", 2), ("c", 0) };

        [Test]
        public void PeakAndDeliveryAreIndependentPerClass()
        {
            var loans = new[]
            {
                ("late", "Z", 1440L, 1460L, 4L),
                ("other", "b", 1430L, 1450L, 5L),
                ("early", "Z", 1430L, 1445L, 3L)
            };
            var original = loans.Clone();
            var stock = Stock.Clone();
            var first = Calculate(Pallets, Stock, loans);
            var second = Calculate(Pallets, Stock, loans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Ready, first.Status);
            Assert.AreEqual(3, first.Results.Count);
            var r = first.Results;
            Assert.AreEqual(("Z", 7L, 5L), (r[0].ClassId, r[0].Peak, r[0].ToDeliver));
            Assert.AreEqual(("b", 5L, 0L), (r[1].ClassId, r[1].Peak, r[1].ToDeliver));
            Assert.AreEqual(("c", 0L, 0L), (r[2].ClassId, r[2].Peak, r[2].ToDeliver));
            Assert.AreEqual(first.Results, second.Results);
            Assert.AreEqual(original, loans);
            Assert.AreEqual(stock, Stock);
        }

        [Test]
        public void ReturnPrecedesIssueEvenWhenIssueIdSortsFirst()
        {
            var plan = Calculate(Pallets, Stock, new[]
            {
                ("a", "Z", 10L, long.MaxValue, 2L),
                ("z", "Z", 0L, 10L, long.MaxValue)
            });
            Assert.AreEqual(Outcome.Ready, plan.Status);
            Assert.AreEqual(long.MaxValue, plan.Results[0].Peak);
            Assert.AreEqual(long.MaxValue - 2, plan.Results[0].ToDeliver);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Calculate(null, null, null);
            var blocked = Calculate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.BlockedByCargo, unknown.Status);
            Assert.IsNull(unknown.Results);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.BlockedByCargo, blocked.Status);
            Assert.IsNull(blocked.Results);
        }

        [Test]
        public void RejectsInvalidInventoryAndDuplicateLoans()
        {
            var loans = new[] { ("x", "Z", 0L, 1L, 1L) };
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, null, loans).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, Stock, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new[] { ("Z", -1L) }, loans).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, new[] { ("Z", 0L), ("Z", 1L) }, loans).Status);
            Assert.AreEqual(Outcome.InvalidData, Calculate(Pallets, Stock, new[] { loans[0], loans[0] }).Status);
        }

        [TestCase(" ", "Z", 0, 1, 1)]
        [TestCase("x", "z", 0, 1, 1)]
        [TestCase("x", "Z", -1, 1, 1)]
        [TestCase("x", "Z", 1, 1, 1)]
        [TestCase("x", "Z", 2, 1, 1)]
        [TestCase("x", "Z", 0, 1, 0)]
        public void RejectsInvalidLoan(string id, string width, long from, long to, long count)
        {
            var plan = Calculate(Pallets, Stock, new[] { (id, width, from, to, count) });
            Assert.AreEqual(Outcome.InvalidData, plan.Status);
            Assert.IsNull(plan.Results);
        }

        [Test]
        public void OverflowDiscardsEarlierClasses()
        {
            var plan = Calculate(Pallets, Stock, new[]
            {
                ("a", "b", 0L, 2L, long.MaxValue),
                ("b", "b", 1L, 2L, 1L)
            });
            Assert.AreEqual(Outcome.InvalidData, plan.Status);
            Assert.IsNull(plan.Results);
        }
    }
}
