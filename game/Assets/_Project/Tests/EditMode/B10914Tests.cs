using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassLoanHornBond;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fikcyjny manifest i zdarzenia przeglądu.
    public class B10914Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        readonly Loan[] manifest = { new Loan("a", 900), new Loan("A", 600), new Loan("B", 300) };

        [Test]
        public void IncludesCutoffAndKeepsLateAndMissingBonds()
        {
            var events = new[] { new Return("A", 1441, 0), new Return("a", 1440, 125) };
            var result = Settle(Pallets, manifest, events, 1440);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Settled, result.State);
            var amounts = result.Amounts.Value;
            Assert.AreEqual(775L, amounts.ReleasedGrosz);
            Assert.AreEqual(1025L, amounts.RetainedGrosz);
            Assert.AreEqual(1800L, amounts.ReleasedGrosz + amounts.RetainedGrosz);
            Assert.AreEqual(result, Settle(Pallets, manifest, events, 1440));
            Assert.AreEqual("A", events[0].Id);
            Assert.AreEqual("a", manifest[0].Id);
        }

        [Test]
        public void RepairCannotConsumeAnotherBond()
        {
            var events = new[] { new Return("A", 2, long.MaxValue), new Return("a", 2, 0) };
            var amounts = Settle(Pallets, manifest, events, 2).Amounts.Value;
            Assert.AreEqual(900L, amounts.ReleasedGrosz);
            Assert.AreEqual(900L, amounts.RetainedGrosz);
        }

        [Test]
        public void SecondReturnBlocksSettlementOnlyWhenInScope()
        {
            var events = new[] { new Return("B", 1, 0), new Return("B", 2, 0) };
            Assert.AreEqual(300L, Settle(Pallets, manifest, events, 1).Amounts.Value.ReleasedGrosz);
            var result = Settle(Pallets, manifest, events, 2);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsNull(result.Amounts);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var none = new Return[0];
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, null, none, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, manifest, null, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, manifest, none, -1).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { manifest[0], manifest[0] }, none, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { new Loan(" ", 1) }, none, 0).State);
            Assert.AreEqual(Status.InvalidData, Settle(Pallets, new[] { new Loan("X", -1) }, none, 0).State);
            foreach (var item in new[] { new Return("X", 0, 0), new Return("a", -1, 0),
                         new Return("a", 0, -1), default(Return) })
            {
                var result = Settle(Pallets, manifest, new[] { item }, 0);
                Assert.AreEqual(Status.InvalidData, result.State);
                Assert.IsNull(result.Amounts);
            }
        }

        [Test]
        public void AllowsMaximumAndRejectsOverflow()
        {
            var max = new Loan("X", long.MaxValue);
            var result = Settle(Pallets, new[] { max }, new[] { new Return("X", 0, 0) }, 0);
            Assert.AreEqual(long.MaxValue, result.Amounts.Value.ReleasedGrosz);
            var overflow = Settle(Pallets, new[] { max, manifest[0] }, new Return[0], 0);
            Assert.AreEqual(Status.InvalidData, overflow.State);
            Assert.IsNull(overflow.Amounts);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Settle(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.IsNull(unknown.Amounts);
            var blocked = Settle(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.IsNull(blocked.Amounts);
        }
    }
}
