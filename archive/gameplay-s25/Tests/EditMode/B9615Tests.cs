using System;
using Game.Gameplay;
using NUnit.Framework;
using Bond = Game.Gameplay.ShuttleCaseBond;
using Issue = Game.Gameplay.ShuttleCaseBond.Issue;
using Ret = Game.Gameplay.ShuttleCaseBond.Return;

namespace Game.Tests.EditMode
{
    // B-9615: fictional scenario data, all amounts WORKING_VALUE (grosze).
    public sealed class B9615Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static readonly Issue[] TypicalIssued =
        {
            new Issue("C-3", 50000), new Issue("A-1", 20000), new Issue("B-2", 35000), new Issue("D-4", 10000)
        };

        private static readonly Ret[] TypicalReturns =
        {
            new Ret("B-2", false, 5000), new Ret("C-3", true, 0), new Ret("A-1", false, 99999)
        };

        [Test]
        public void SettlesTypicalScenarioExactly()
        {
            var (fit, status, result) = Bond.Settle(Pallets, TypicalIssued, TypicalReturns);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.AreEqual(Bond.Outcome.Settled, status);
            Assert.AreEqual(4, result.Rows.Count);

            // Protocol order first.
            Assert.AreEqual("B-2", result.Rows[0].Id);
            Assert.AreEqual(35000L, result.Rows[0].DepositGrosz);
            Assert.AreEqual(30000L, result.Rows[0].RefundGrosz);
            Assert.AreEqual(5000L, result.Rows[0].WithheldGrosz);
            Assert.AreEqual(Bond.State.PartiallyWithheld, result.Rows[0].Status);

            Assert.AreEqual("C-3", result.Rows[1].Id);
            Assert.AreEqual(0L, result.Rows[1].RefundGrosz);
            Assert.AreEqual(50000L, result.Rows[1].WithheldGrosz);
            Assert.AreEqual(Bond.State.Withheld, result.Rows[1].Status);

            // Damage above the deposit is capped at the deposit.
            Assert.AreEqual("A-1", result.Rows[2].Id);
            Assert.AreEqual(0L, result.Rows[2].RefundGrosz);
            Assert.AreEqual(20000L, result.Rows[2].WithheldGrosz);
            Assert.AreEqual(Bond.State.Withheld, result.Rows[2].Status);

            // Issued but absent from the final protocol: missing, ordinal after the rest.
            Assert.AreEqual("D-4", result.Rows[3].Id);
            Assert.AreEqual(0L, result.Rows[3].RefundGrosz);
            Assert.AreEqual(10000L, result.Rows[3].WithheldGrosz);
            Assert.AreEqual(Bond.State.Withheld, result.Rows[3].Status);

            Assert.AreEqual(30000L, result.RefundedGrosz);
            Assert.AreEqual(85000L, result.WithheldGrosz);
            Assert.AreEqual(115000L, result.RefundedGrosz + result.WithheldGrosz);
        }

        [Test]
        public void CapsDamageAtDepositOfOneCase()
        {
            var (fit, status, result) = Bond.Settle(Pallets,
                new[] { new Issue("K-1", 10000) },
                new[] { new Ret("K-1", false, 25000) });
            Assert.AreEqual(Bond.Outcome.Settled, status);
            Assert.AreEqual(0L, result.Rows[0].RefundGrosz);
            Assert.AreEqual(10000L, result.Rows[0].WithheldGrosz);
            Assert.AreEqual(Bond.State.Withheld, result.Rows[0].Status);
            Assert.AreEqual(0L, result.RefundedGrosz);
            Assert.AreEqual(10000L, result.WithheldGrosz);

            // Damage exactly equal to the deposit also withholds everything.
            var exact = Bond.Settle(Pallets,
                new[] { new Issue("K-1", 10000) },
                new[] { new Ret("K-1", false, 10000) }).Result;
            Assert.AreEqual(0L, exact.Rows[0].RefundGrosz);
            Assert.AreEqual(10000L, exact.Rows[0].WithheldGrosz);
            Assert.AreEqual(Bond.State.Withheld, exact.Rows[0].Status);

            // Clean return refunds the full deposit.
            var clean = Bond.Settle(Pallets,
                new[] { new Issue("K-1", 10000) },
                new[] { new Ret("K-1", false, 0) }).Result;
            Assert.AreEqual(10000L, clean.RefundedGrosz);
            Assert.AreEqual(0L, clean.WithheldGrosz);
            Assert.AreEqual(Bond.State.Refunded, clean.Rows[0].Status);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var issued = new[] { new Issue("A-1", 100) };
            var returns = new[] { new Ret("A-1", false, 0) };

            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, null, returns).Status);
            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, issued, null).Status);
            Assert.IsNull(Bond.Settle(Pallets, null, returns).Result);

            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, new[] { new Issue(" ", 1) }, returns).Status);
            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, new[] { new Issue("A", 1), new Issue("A", 2) }, returns).Status);
            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, new[] { new Issue("A", -1) }, returns).Status);
            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets,
                new[] { new Issue("A", long.MaxValue), new Issue("B", 1) }, returns).Status);

            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, issued, new[] { new Ret(" ", false, 0) }).Status);
            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, issued, new[] { new Ret("X-9", false, 0) }).Status);
            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, issued,
                new[] { new Ret("A-1", false, 0), new Ret("A-1", true, 0) }).Status);
            Assert.AreEqual(Bond.Outcome.InvalidData, Bond.Settle(Pallets, issued, new[] { new Ret("A-1", false, -1) }).Status);
        }

        [Test]
        public void GatePrecedesValidationAndCoversThreeVerdicts()
        {
            var unknown = Bond.Settle(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Bond.Outcome.FitBlocked, unknown.Status);
            Assert.IsNull(unknown.Result);

            var unknownBits = Bond.Settle((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Fit);
            Assert.IsNull(unknownBits.Result);

            var incompatible = Bond.Settle(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Bond.Outcome.FitBlocked, incompatible.Status);
            Assert.IsNull(incompatible.Result);

            var compatible = Bond.Settle(Pallets, TypicalIssued, TypicalReturns);
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatible.Fit);
            Assert.AreEqual(Bond.Outcome.Settled, compatible.Status);
            Assert.IsNotNull(compatible.Result);
        }

        [Test]
        public void RepeatDoesNotMutateInputs()
        {
            var issued = new[] { new Issue("B", 300), new Issue("A", 200) };
            var returns = new[] { new Ret("A", false, 50) };
            var first = Bond.Settle(Pallets, issued, returns);
            var second = Bond.Settle(Pallets, issued, returns);

            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.Result.RefundedGrosz, second.Result.RefundedGrosz);
            Assert.AreEqual(first.Result.WithheldGrosz, second.Result.WithheldGrosz);
            Assert.AreEqual(first.Result.Rows.Count, second.Result.Rows.Count);
            for (int i = 0; i < first.Result.Rows.Count; i++)
            {
                Assert.AreEqual(first.Result.Rows[i].Id, second.Result.Rows[i].Id);
                Assert.AreEqual(first.Result.Rows[i].RefundGrosz, second.Result.Rows[i].RefundGrosz);
                Assert.AreEqual(first.Result.Rows[i].WithheldGrosz, second.Result.Rows[i].WithheldGrosz);
            }

            // Unlisted "B" sorts after protocol rows by ordinal ID; inputs keep their order.
            Assert.AreEqual("A", first.Result.Rows[0].Id);
            Assert.AreEqual("B", first.Result.Rows[1].Id);
            Assert.AreEqual(150L, first.Result.RefundedGrosz);
            Assert.AreEqual(350L, first.Result.WithheldGrosz);
            Assert.AreEqual("B", issued[0].Id);
            Assert.AreEqual(300L, issued[0].DepositGrosz);
            Assert.AreEqual("A", returns[0].Id);
            Assert.AreEqual(50L, returns[0].DamageGrosz);
        }
    }
}
