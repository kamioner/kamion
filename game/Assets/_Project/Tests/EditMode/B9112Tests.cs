using System;
using Game.Gameplay;
using NUnit.Framework;
using Contract = Game.Gameplay.EventHireDeposit.Contract;
using ErrorCode = Game.Gameplay.EventHireDeposit.ErrorCode;
using Finding = Game.Gameplay.EventHireDeposit.Finding;
using IssuedLine = Game.Gameplay.EventHireDeposit.IssuedLine;
using Result = Game.Gameplay.EventHireDeposit.Result;
using Status = Game.Gameplay.EventHireDeposit.Status;
using Tariff = Game.Gameplay.EventHireDeposit.Tariff;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie event-hire pieces, minutes and grosze.
    public sealed class B9112Tests
    {
        private static readonly Contract TypicalContract = new Contract("UM-SUP-01", 50000);
        private static readonly IssuedLine[] TypicalIssued =
        {
            new IssuedLine("STOL-180", 10),
            new IssuedLine("KRZESLO-SKLAD", 40)
        };
        private static readonly Tariff[] TypicalTariffs =
        {
            new Tariff("KRZESLO-SKLAD", 4500, 1200),
            new Tariff("STOL-180", 12000, 3500)
        };
        private static readonly Finding[] TypicalFindings =
        {
            new Finding("F-03", "KRZESLO-SKLAD", 1520, 2, 1),
            new Finding("F-01", "STOL-180", 1500, 1, 0),
            new Finding("F-02", "KRZESLO-SKLAD", 1500, 0, 3)
        };

        [Test]
        public void TypicalDisjointFindingsSplitDepositRefundAndSurcharge()
        {
            Result result = EventHireDeposit.Settle(
                TypicalContract, TypicalIssued, TypicalTariffs, TypicalFindings);

            Assert.AreEqual(Status.Settled, result.Status);
            Assert.AreEqual(ErrorCode.None, result.Error);
            Assert.IsNull(result.ErrorDetail);
            Assert.AreEqual("UM-SUP-01", result.ContractId);
            Assert.AreEqual(50000L, result.DepositGrosze);
            // 1*12000 + 2*4500 + 4*1200 = 25800; refund 24200; surcharge 0.
            Assert.AreEqual(25800L, result.CostGrosze);
            Assert.AreEqual(25800L, result.RetainedGrosze);
            Assert.AreEqual(24200L, result.RefundGrosze);
            Assert.AreEqual(0L, result.SurchargeGrosze);
            Assert.AreEqual(2, result.Charges.Count);
            AssertCharge(result.Charges[0], "KRZESLO-SKLAD", 40, 2, 4, 4500, 1200, 9000, 4800, 13800);
            AssertCharge(result.Charges[1], "STOL-180", 10, 1, 0, 12000, 3500, 12000, 0, 12000);
            Assert.AreEqual(3, result.Findings.Count);
            AssertFinding(result.Findings[0], "F-01", "STOL-180", 1500, 1, 0, 1, 0);
            AssertFinding(result.Findings[1], "F-02", "KRZESLO-SKLAD", 1500, 0, 3, 0, 3);
            AssertFinding(result.Findings[2], "F-03", "KRZESLO-SKLAD", 1520, 2, 1, 2, 4);
        }

        [Test]
        public void CostEqualToDepositLeavesRefundAndSurchargeZero()
        {
            var issued = new[] { new IssuedLine("STOL-180", 4) };
            var tariffs = new[] { new Tariff("STOL-180", 10000, 2500) };

            Result equal = EventHireDeposit.Settle(
                new Contract("UM-EQ", 20000),
                issued,
                tariffs,
                new[] { new Finding("EQ-1", "STOL-180", 10, 2, 0) });
            Assert.AreEqual(Status.Settled, equal.Status);
            Assert.AreEqual(20000L, equal.CostGrosze);
            Assert.AreEqual(20000L, equal.RetainedGrosze);
            Assert.AreEqual(0L, equal.RefundGrosze);
            Assert.AreEqual(0L, equal.SurchargeGrosze);

            Result under = EventHireDeposit.Settle(
                new Contract("UM-EQ", 20000),
                issued,
                tariffs,
                new[] { new Finding("EQ-2", "STOL-180", 10, 1, 0) });
            Assert.AreEqual(10000L, under.CostGrosze);
            Assert.AreEqual(10000L, under.RetainedGrosze);
            Assert.AreEqual(10000L, under.RefundGrosze);
            Assert.AreEqual(0L, under.SurchargeGrosze);

            Result over = EventHireDeposit.Settle(
                new Contract("UM-EQ", 20000),
                issued,
                tariffs,
                new[] { new Finding("EQ-3", "STOL-180", 10, 2, 1) });
            Assert.AreEqual(22500L, over.CostGrosze);
            Assert.AreEqual(20000L, over.RetainedGrosze);
            Assert.AreEqual(0L, over.RefundGrosze);
            Assert.AreEqual(2500L, over.SurchargeGrosze);

            Result intact = EventHireDeposit.Settle(
                new Contract("UM-EQ", 20000),
                issued,
                tariffs,
                Array.Empty<Finding>());
            Assert.AreEqual(Status.Settled, intact.Status);
            Assert.AreEqual(0L, intact.CostGrosze);
            Assert.AreEqual(0L, intact.RetainedGrosze);
            Assert.AreEqual(20000L, intact.RefundGrosze);
            Assert.AreEqual(0L, intact.SurchargeGrosze);
        }

        [Test]
        public void NoSolutionAndInvalidDataAreDistinguished()
        {
            Result empty = EventHireDeposit.Settle(
                new Contract("UM-EMPTY", 1000),
                Array.Empty<IssuedLine>(),
                Array.Empty<Tariff>(),
                Array.Empty<Finding>());
            Assert.AreEqual(Status.NoSolution, empty.Status);
            Assert.AreEqual(ErrorCode.NothingToSettle, empty.Error);
            Assert.IsNotNull(empty.ErrorDetail);
            Assert.AreEqual(0, empty.Charges.Count);
            Assert.AreEqual(0L, empty.CostGrosze);

            Result catalogOnly = EventHireDeposit.Settle(
                new Contract("UM-EMPTY", 1000),
                Array.Empty<IssuedLine>(),
                new[] { new Tariff("STOL-180", 100, 50) },
                Array.Empty<Finding>());
            Assert.AreEqual(Status.NoSolution, catalogOnly.Status);

            AssertInvalid(
                EventHireDeposit.Settle(new Contract("UM-EMPTY", 1000), null, TypicalTariffs, TypicalFindings),
                ErrorCode.NullInput);
            AssertInvalid(
                EventHireDeposit.Settle(
                    new Contract("UM-EMPTY", 1000),
                    Array.Empty<IssuedLine>(),
                    TypicalTariffs,
                    new[] { new Finding("F-X", "STOL-180", 1, 1, 0) }),
                ErrorCode.UnknownIssuedModel);
        }

        [Test]
        public void RejectsNullEmptyDuplicatesRangesUnknownReferencesAndOverlap()
        {
            AssertInvalid(
                EventHireDeposit.Settle(TypicalContract, TypicalIssued, null, TypicalFindings),
                ErrorCode.NullInput);
            AssertInvalid(
                EventHireDeposit.Settle(TypicalContract, TypicalIssued, TypicalTariffs, null),
                ErrorCode.NullInput);
            AssertInvalid(
                EventHireDeposit.Settle(new Contract(" UM-SUP-01", 50000), TypicalIssued, TypicalTariffs, TypicalFindings),
                ErrorCode.InvalidContract);
            AssertInvalid(
                EventHireDeposit.Settle(new Contract("UM-SUP-01", -1), TypicalIssued, TypicalTariffs, TypicalFindings),
                ErrorCode.InvalidContract);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    new[] { new IssuedLine("STOL-180", 10), new IssuedLine("STOL-180", 2) },
                    TypicalTariffs,
                    TypicalFindings),
                ErrorCode.DuplicateIssued);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    TypicalIssued,
                    new[] { new Tariff("STOL-180", 1, 1), new Tariff("STOL-180", 2, 2), new Tariff("KRZESLO-SKLAD", 1, 1) },
                    TypicalFindings),
                ErrorCode.DuplicateTariff);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    new[] { new IssuedLine("STOL-180", 0), new IssuedLine("KRZESLO-SKLAD", 40) },
                    TypicalTariffs,
                    TypicalFindings),
                ErrorCode.InvalidIssuedQuantity);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    TypicalIssued,
                    new[] { new Tariff("STOL-180", -1, 3500), new Tariff("KRZESLO-SKLAD", 4500, 1200) },
                    TypicalFindings),
                ErrorCode.InvalidRate);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    TypicalIssued,
                    new[] { new Tariff("STOL-180", 12000, 3500) },
                    TypicalFindings),
                ErrorCode.MissingTariff);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    TypicalIssued,
                    TypicalTariffs,
                    new[] { new Finding("F-01", "STOL-180", 1500, 1, 0), new Finding("F-01", "STOL-180", 1501, 0, 1) }),
                ErrorCode.DuplicateFindingId);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    TypicalIssued,
                    TypicalTariffs,
                    new[] { new Finding("F-01", "STOL-180", -1, 1, 0) }),
                ErrorCode.InvalidFindingMinute);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    TypicalIssued,
                    TypicalTariffs,
                    new[] { new Finding("F-01", "STOL-180", 1500, 0, 0) }),
                ErrorCode.InvalidFindingQuantity);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    TypicalIssued,
                    TypicalTariffs,
                    new[] { new Finding("F-01", "OBCY", 1500, 1, 0) }),
                ErrorCode.UnknownIssuedModel);
            AssertInvalid(
                EventHireDeposit.Settle(
                    TypicalContract,
                    new[] { new IssuedLine("STOL-180 ", 10), new IssuedLine("KRZESLO-SKLAD", 40) },
                    TypicalTariffs,
                    TypicalFindings),
                ErrorCode.EmptyId);

            // 6 missing + 5 damaged exceeds 10 issued: the same pieces cannot be both.
            Result overlap = EventHireDeposit.Settle(
                TypicalContract,
                new[] { new IssuedLine("STOL-180", 10) },
                new[] { new Tariff("STOL-180", 12000, 3500) },
                new[]
                {
                    new Finding("A", "STOL-180", 20, 6, 0),
                    new Finding("B", "STOL-180", 21, 0, 5)
                });
            AssertInvalid(overlap, ErrorCode.DisjointViolation);

            Result sameFindingOverlap = EventHireDeposit.Settle(
                TypicalContract,
                new[] { new IssuedLine("STOL-180", 10) },
                new[] { new Tariff("STOL-180", 12000, 3500) },
                new[] { new Finding("C", "STOL-180", 20, 6, 5) });
            AssertInvalid(sameFindingOverlap, ErrorCode.DisjointViolation);
        }

        [Test]
        public void HandlesMaxLongAndDetectsOverflow()
        {
            Result maxOk = EventHireDeposit.Settle(
                new Contract("UM-MAX", long.MaxValue),
                new[] { new IssuedLine("STOL-180", 1) },
                new[] { new Tariff("STOL-180", 0, 0) },
                Array.Empty<Finding>());
            Assert.AreEqual(Status.Settled, maxOk.Status);
            Assert.AreEqual(0L, maxOk.CostGrosze);
            Assert.AreEqual(long.MaxValue, maxOk.RefundGrosze);

            Result productOverflow = EventHireDeposit.Settle(
                new Contract("UM-MAX", 100),
                new[] { new IssuedLine("STOL-180", long.MaxValue) },
                new[] { new Tariff("STOL-180", 2, 0) },
                new[] { new Finding("M1", "STOL-180", 0, long.MaxValue, 0) });
            AssertInvalid(productOverflow, ErrorCode.Overflow);

            Result sumOverflow = EventHireDeposit.Settle(
                new Contract("UM-MAX", 100),
                new[] { new IssuedLine("A", 1), new IssuedLine("B", 1) },
                new[] { new Tariff("A", long.MaxValue, 0), new Tariff("B", 1, 0) },
                new[]
                {
                    new Finding("S1", "A", 1, 1, 0),
                    new Finding("S2", "B", 2, 1, 0)
                });
            AssertInvalid(sumOverflow, ErrorCode.Overflow);

            Result qtyOverflow = EventHireDeposit.Settle(
                new Contract("UM-MAX", 100),
                new[] { new IssuedLine("STOL-180", long.MaxValue) },
                new[] { new Tariff("STOL-180", 1, 1) },
                new[] { new Finding("Q1", "STOL-180", 0, long.MaxValue, 1) });
            AssertInvalid(qtyOverflow, ErrorCode.Overflow);
        }

        [Test]
        public void SameMinuteFindingsFollowOrdinalIdAndKeepEventOrder()
        {
            var issued = new[]
            {
                new IssuedLine("stol", 3),
                new IssuedLine("STOL", 3)
            };
            var tariffs = new[]
            {
                new Tariff("stol", 100, 10),
                new Tariff("STOL", 200, 20)
            };
            var findings = new[]
            {
                new Finding("R-a", "stol", 1440, 1, 0),
                new Finding("R-B", "STOL", 1440, 0, 1),
                new Finding("R-A", "STOL", 1440, 1, 0),
                new Finding("later", "stol", 1441, 0, 1)
            };

            Result result = EventHireDeposit.Settle(new Contract("UM-ORD", 1000), issued, tariffs, findings);
            Assert.AreEqual(Status.Settled, result.Status);
            Assert.AreEqual(4, result.Findings.Count);
            Assert.AreEqual("R-A", result.Findings[0].FindingId);
            Assert.AreEqual("R-B", result.Findings[1].FindingId);
            Assert.AreEqual("R-a", result.Findings[2].FindingId);
            Assert.AreEqual("later", result.Findings[3].FindingId);
            Assert.AreEqual(1440L, result.Findings[0].Minute);
            Assert.AreEqual("STOL", result.Charges[0].ModelId);
            Assert.AreEqual("stol", result.Charges[1].ModelId);
            // STOL: 1 missing * 200 + 1 damaged * 20 = 220; stol: 1*100 + 1*10 = 110; cost 330.
            Assert.AreEqual(330L, result.CostGrosze);
            Assert.AreEqual(670L, result.RefundGrosze);
            Assert.AreEqual(1L, result.Findings[0].MissingAfter);
            Assert.AreEqual(1L, result.Findings[1].DamagedAfter);
            Assert.AreEqual(1L, result.Findings[2].MissingAfter);
            Assert.AreEqual(1L, result.Findings[3].DamagedAfter);
        }

        [Test]
        public void RepeatAndInputPermutationAreDeterministicWithoutMutatingInputs()
        {
            var issued = (IssuedLine[])TypicalIssued.Clone();
            var tariffs = (Tariff[])TypicalTariffs.Clone();
            var findings = (Finding[])TypicalFindings.Clone();
            var issuedCopy = (IssuedLine[])issued.Clone();
            var tariffsCopy = (Tariff[])tariffs.Clone();
            var findingsCopy = (Finding[])findings.Clone();

            Result first = EventHireDeposit.Settle(TypicalContract, issued, tariffs, findings);
            Result second = EventHireDeposit.Settle(TypicalContract, issued, tariffs, findings);
            var permuted = new[] { TypicalFindings[1], TypicalFindings[2], TypicalFindings[0] };
            Result third = EventHireDeposit.Settle(TypicalContract, TypicalIssued, TypicalTariffs, permuted);

            Assert.AreEqual(first.CostGrosze, second.CostGrosze);
            Assert.AreEqual(first.RefundGrosze, second.RefundGrosze);
            Assert.AreEqual(first.CostGrosze, third.CostGrosze);
            Assert.AreEqual(first.Findings[0].FindingId, third.Findings[0].FindingId);
            Assert.AreEqual(first.Findings[2].FindingId, third.Findings[2].FindingId);
            Assert.AreEqual(issuedCopy[0].ModelId, issued[0].ModelId);
            Assert.AreEqual(issuedCopy[1].Quantity, issued[1].Quantity);
            Assert.AreEqual(tariffsCopy[0].ModelId, tariffs[0].ModelId);
            Assert.AreEqual(tariffsCopy[1].MissingRateGrosze, tariffs[1].MissingRateGrosze);
            Assert.AreEqual(findingsCopy[0].Id, findings[0].Id);
            Assert.AreEqual(findingsCopy[1].Minute, findings[1].Minute);
            Assert.AreEqual(findingsCopy[2].DamagedQty, findings[2].DamagedQty);
            Assert.AreEqual("F-03", findings[0].Id);
            Assert.AreEqual("KRZESLO-SKLAD", TypicalIssued[1].ModelId);
        }

        private static void AssertInvalid(Result result, ErrorCode error)
        {
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.AreEqual(error, result.Error);
            Assert.IsNotNull(result.ErrorDetail);
            Assert.AreEqual(0, result.Charges.Count);
            Assert.AreEqual(0, result.Findings.Count);
            Assert.AreEqual(0L, result.CostGrosze);
            Assert.AreEqual(0L, result.RetainedGrosze);
            Assert.AreEqual(0L, result.RefundGrosze);
            Assert.AreEqual(0L, result.SurchargeGrosze);
        }

        private static void AssertCharge(
            EventHireDeposit.ModelCharge charge,
            string modelId,
            long issued,
            long missing,
            long damaged,
            long missingRate,
            long damageRate,
            long missingCharge,
            long damageCharge,
            long total)
        {
            Assert.AreEqual(modelId, charge.ModelId);
            Assert.AreEqual(issued, charge.Issued);
            Assert.AreEqual(missing, charge.MissingQty);
            Assert.AreEqual(damaged, charge.DamagedQty);
            Assert.AreEqual(missingRate, charge.MissingRateGrosze);
            Assert.AreEqual(damageRate, charge.DamageRateGrosze);
            Assert.AreEqual(missingCharge, charge.MissingChargeGrosze);
            Assert.AreEqual(damageCharge, charge.DamageChargeGrosze);
            Assert.AreEqual(total, charge.ChargeGrosze);
        }

        private static void AssertFinding(
            EventHireDeposit.SettledFinding finding,
            string id,
            string modelId,
            long minute,
            long missing,
            long damaged,
            long missingAfter,
            long damagedAfter)
        {
            Assert.AreEqual(id, finding.FindingId);
            Assert.AreEqual(modelId, finding.ModelId);
            Assert.AreEqual(minute, finding.Minute);
            Assert.AreEqual(missing, finding.MissingQty);
            Assert.AreEqual(damaged, finding.DamagedQty);
            Assert.AreEqual(missingAfter, finding.MissingAfter);
            Assert.AreEqual(damagedAfter, finding.DamagedAfter);
        }
    }
}
