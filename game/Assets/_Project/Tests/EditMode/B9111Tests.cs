using System;
using Game.Gameplay;
using NUnit.Framework;
using Contract = Game.Gameplay.EventHireReturn.Contract;
using ErrorCode = Game.Gameplay.EventHireReturn.ErrorCode;
using IssuedLine = Game.Gameplay.EventHireReturn.IssuedLine;
using ReturnEntry = Game.Gameplay.EventHireReturn.ReturnEntry;
using Status = Game.Gameplay.EventHireReturn.Status;

namespace Game.Tests.EditMode
{
    // Fikcyjne dane zleceń wynajmu wyposażenia na Podlasiu (WORKING_VALUE).
    public sealed class B9111Tests
    {
        [Test]
        public void TypicalMultiContractReturnComputesExactShortagesAndDamagedSeparately()
        {
            var contracts = new[]
            {
                new Contract("U-TYK-02", new[]
                {
                    new IssuedLine("NAMIOT-3X3", 4L),
                    new IssuedLine("KRZ-BIALE", 60L)
                }),
                new Contract("U-SUP-01", new[]
                {
                    new IssuedLine("STOL-200", 20L),
                    new IssuedLine("KRZ-BIALE", 100L)
                })
            };

            var returns = new[]
            {
                new ReturnEntry("r2", "U-SUP-01", "KRZ-BIALE", 120L, 70L, 5L),
                new ReturnEntry("r4", "U-TYK-02", "KRZ-BIALE", 180L, 58L, 1L),
                new ReturnEntry("r1", "U-SUP-01", "KRZ-BIALE", 90L, 20L, 0L),
                new ReturnEntry("r5", "U-TYK-02", "NAMIOT-3X3", 200L, 4L, 0L),
                new ReturnEntry("r3", "U-SUP-01", "STOL-200", 150L, 18L, 2L)
            };

            var res = EventHireReturn.Reconcile(contracts, returns);

            Assert.AreEqual(Status.Ok, res.Status);
            Assert.IsTrue(res.IsSuccess);
            Assert.IsNull(res.Error);

            Assert.AreEqual(184L, res.TotalIssued);
            Assert.AreEqual(170L, res.TotalWorkingReturned);
            Assert.AreEqual(8L, res.TotalDamagedReturned);
            Assert.AreEqual(6L, res.TotalMissing);
            Assert.AreEqual(res.TotalIssued, res.TotalWorkingReturned + res.TotalDamagedReturned + res.TotalMissing);

            Assert.AreEqual(4, res.Lines.Count);
            AssertLine(res.Lines[0], "U-SUP-01", "KRZ-BIALE", 100L, 90L, 5L, 95L, 5L);
            AssertLine(res.Lines[1], "U-SUP-01", "STOL-200", 20L, 18L, 2L, 20L, 0L);
            AssertLine(res.Lines[2], "U-TYK-02", "KRZ-BIALE", 60L, 58L, 1L, 59L, 1L);
            AssertLine(res.Lines[3], "U-TYK-02", "NAMIOT-3X3", 4L, 4L, 0L, 4L, 0L);

            Assert.AreEqual(2, res.ShortageLines.Count);
            AssertLine(res.ShortageLines[0], "U-SUP-01", "KRZ-BIALE", 100L, 90L, 5L, 95L, 5L);
            AssertLine(res.ShortageLines[1], "U-TYK-02", "KRZ-BIALE", 60L, 58L, 1L, 59L, 1L);

            Assert.AreEqual(3, res.DamagedLines.Count);
            AssertLine(res.DamagedLines[0], "U-SUP-01", "KRZ-BIALE", 100L, 90L, 5L, 95L, 5L);
            AssertLine(res.DamagedLines[1], "U-SUP-01", "STOL-200", 20L, 18L, 2L, 20L, 0L);
            AssertLine(res.DamagedLines[2], "U-TYK-02", "KRZ-BIALE", 60L, 58L, 1L, 59L, 1L);

            Assert.AreEqual(2, res.Contracts.Count);
            Assert.AreEqual("U-SUP-01", res.Contracts[0].ContractId);
            Assert.AreEqual(120L, res.Contracts[0].Issued);
            Assert.AreEqual(108L, res.Contracts[0].WorkingReturned);
            Assert.AreEqual(7L, res.Contracts[0].DamagedReturned);
            Assert.AreEqual(5L, res.Contracts[0].Missing);

            Assert.AreEqual("U-TYK-02", res.Contracts[1].ContractId);
            Assert.AreEqual(64L, res.Contracts[1].Issued);
            Assert.AreEqual(62L, res.Contracts[1].WorkingReturned);
            Assert.AreEqual(1L, res.Contracts[1].DamagedReturned);
            Assert.AreEqual(1L, res.Contracts[1].Missing);

            Assert.AreEqual(3, res.Models.Count);
            Assert.AreEqual("KRZ-BIALE", res.Models[0].ModelId);
            Assert.AreEqual(160L, res.Models[0].Issued);
            Assert.AreEqual(148L, res.Models[0].WorkingReturned);
            Assert.AreEqual(6L, res.Models[0].DamagedReturned);
            Assert.AreEqual(6L, res.Models[0].Missing);

            Assert.AreEqual("NAMIOT-3X3", res.Models[1].ModelId);
            Assert.AreEqual(4L, res.Models[1].Issued);
            Assert.AreEqual(4L, res.Models[1].WorkingReturned);
            Assert.AreEqual(0L, res.Models[1].DamagedReturned);
            Assert.AreEqual(0L, res.Models[1].Missing);

            Assert.AreEqual("STOL-200", res.Models[2].ModelId);
            Assert.AreEqual(20L, res.Models[2].Issued);
            Assert.AreEqual(18L, res.Models[2].WorkingReturned);
            Assert.AreEqual(2L, res.Models[2].DamagedReturned);
            Assert.AreEqual(0L, res.Models[2].Missing);

            Assert.AreEqual(5, res.Events.Count);
            Assert.AreEqual("r1", res.Events[0].ReturnId);
            Assert.AreEqual(80L, res.Events[0].LineRemainingAfter);
            Assert.AreEqual("r2", res.Events[1].ReturnId);
            Assert.AreEqual(5L, res.Events[1].LineRemainingAfter);
            Assert.AreEqual("r3", res.Events[2].ReturnId);
            Assert.AreEqual(0L, res.Events[2].LineRemainingAfter);
            Assert.AreEqual("r4", res.Events[3].ReturnId);
            Assert.AreEqual(1L, res.Events[3].LineRemainingAfter);
            Assert.AreEqual("r5", res.Events[4].ReturnId);
            Assert.AreEqual(0L, res.Events[4].LineRemainingAfter);
        }

        [Test]
        public void SurplusInOneContractIsErrorEvenWithShortageInAnother()
        {
            var contracts = new[]
            {
                new Contract("U1", new[] { new IssuedLine("KRZ-BIALE", 10L) }),
                new Contract("U2", new[] { new IssuedLine("KRZ-BIALE", 10L) })
            };

            // Globalna suma to 20/20, ale U1 ma nadwyżkę +1 przy niedoborze -1 w U2.
            var crossSurplus = new[]
            {
                new ReturnEntry("r-over", "U1", "KRZ-BIALE", 30L, 11L, 0L),
                new ReturnEntry("r-short", "U2", "KRZ-BIALE", 35L, 9L, 0L)
            };
            var res = EventHireReturn.Reconcile(contracts, crossSurplus);
            Assert.AreEqual(Status.InvalidData, res.Status);
            Assert.IsFalse(res.IsSuccess);
            Assert.AreEqual(ErrorCode.SurplusReturned, res.Error.Code);
            Assert.AreEqual("U1", res.Error.ContractId);
            Assert.AreEqual("KRZ-BIALE", res.Error.ModelId);
            Assert.AreEqual("r-over", res.Error.ReturnId);
            Assert.AreEqual(30L, res.Error.Minute);
            Assert.AreEqual(0, res.Lines.Count);

            // Uszkodzone sztuki też liczą się do nadwyżki.
            var damagedSurplus = new[]
            {
                new ReturnEntry("r-dmg", "U1", "KRZ-BIALE", 40L, 6L, 5L)
            };
            var resDmg = EventHireReturn.Reconcile(contracts, damagedSurplus);
            Assert.AreEqual(Status.InvalidData, resDmg.Status);
            Assert.AreEqual(ErrorCode.SurplusReturned, resDmg.Error.Code);
            Assert.AreEqual("r-dmg", resDmg.Error.ReturnId);

            // Nadwyżka narastająca z dwóch wpisów w tej samej minucie — deterministycznie raportuje r-b (po r-a).
            var sameMinuteSurplus = new[]
            {
                new ReturnEntry("r-b", "U1", "KRZ-BIALE", 50L, 6L, 0L),
                new ReturnEntry("r-a", "U1", "KRZ-BIALE", 50L, 5L, 0L)
            };
            var resSplit = EventHireReturn.Reconcile(contracts, sameMinuteSurplus);
            Assert.AreEqual(Status.InvalidData, resSplit.Status);
            Assert.AreEqual(ErrorCode.SurplusReturned, resSplit.Error.Code);
            Assert.AreEqual("r-b", resSplit.Error.ReturnId);
        }

        [Test]
        public void NoSolutionAndEmptyReturnsAreDistinguished()
        {
            var noSolution = EventHireReturn.Reconcile(Array.Empty<Contract>(), Array.Empty<ReturnEntry>());
            Assert.AreEqual(Status.NoSolution, noSolution.Status);
            Assert.IsFalse(noSolution.IsSuccess);
            Assert.AreEqual(ErrorCode.NoIssuedItems, noSolution.Error.Code);
            Assert.AreEqual(0, noSolution.Lines.Count);

            var contracts = new[] { new Contract("U1", new[] { new IssuedLine("STOL-200", 12L) }) };
            var allMissing = EventHireReturn.Reconcile(contracts, Array.Empty<ReturnEntry>());
            Assert.AreEqual(Status.Ok, allMissing.Status);
            Assert.AreEqual(12L, allMissing.TotalIssued);
            Assert.AreEqual(0L, allMissing.TotalWorkingReturned);
            Assert.AreEqual(0L, allMissing.TotalDamagedReturned);
            Assert.AreEqual(12L, allMissing.TotalMissing);
            Assert.AreEqual(1, allMissing.ShortageLines.Count);
            Assert.AreEqual(0, allMissing.DamagedLines.Count);
            Assert.AreEqual(0, allMissing.Events.Count);
        }

        [Test]
        public void RejectsNullEmptyDuplicatesRangesAndUnknownReferences()
        {
            var validContract = new Contract("U1", new[] { new IssuedLine("M1", 5L) });
            var validContracts = new[] { validContract };
            var validReturn = new ReturnEntry("r1", "U1", "M1", 0L, 2L, 1L);

            AssertInvalid(EventHireReturn.Reconcile(null, Array.Empty<ReturnEntry>()), ErrorCode.NullInput);
            AssertInvalid(EventHireReturn.Reconcile(validContracts, null), ErrorCode.NullInput);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { new Contract(" ", new[] { new IssuedLine("M1", 1L) }) },
                Array.Empty<ReturnEntry>()), ErrorCode.EmptyId);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { validContract, validContract },
                Array.Empty<ReturnEntry>()), ErrorCode.DuplicateContract);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { new Contract("U1", null) },
                Array.Empty<ReturnEntry>()), ErrorCode.InvalidContract);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { new Contract("U1", Array.Empty<IssuedLine>()) },
                Array.Empty<ReturnEntry>()), ErrorCode.InvalidContract);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { new Contract("U1", new[] { new IssuedLine("", 1L) }) },
                Array.Empty<ReturnEntry>()), ErrorCode.EmptyId);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { new Contract("U1", new[] { new IssuedLine("M1", 2L), new IssuedLine("M1", 3L) }) },
                Array.Empty<ReturnEntry>()), ErrorCode.DuplicateIssuedLine);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { new Contract("U1", new[] { new IssuedLine("M1", 0L) }) },
                Array.Empty<ReturnEntry>()), ErrorCode.InvalidIssuedQuantity);
            AssertInvalid(EventHireReturn.Reconcile(
                new[] { new Contract("U1", new[] { new IssuedLine("M1", -2L) }) },
                Array.Empty<ReturnEntry>()), ErrorCode.InvalidIssuedQuantity);

            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("", "U1", "M1", 1L, 1L, 0L) }), ErrorCode.EmptyId);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", " ", "M1", 1L, 1L, 0L) }), ErrorCode.EmptyId);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", "U1", " ", 1L, 1L, 0L) }), ErrorCode.EmptyId);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { validReturn, validReturn }), ErrorCode.DuplicateReturnId);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", "U1", "M1", -1L, 1L, 0L) }), ErrorCode.InvalidReturnMinute);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", "U1", "M1", 1L, -1L, 1L) }), ErrorCode.InvalidReturnQuantity);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", "U1", "M1", 1L, 1L, -1L) }), ErrorCode.InvalidReturnQuantity);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", "U1", "M1", 1L, 0L, 0L) }), ErrorCode.InvalidReturnQuantity);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", "U-BRAK", "M1", 1L, 1L, 0L) }), ErrorCode.UnknownContract);
            AssertInvalid(EventHireReturn.Reconcile(
                Array.Empty<Contract>(),
                new[] { new ReturnEntry("r1", "U1", "M1", 1L, 1L, 0L) }), ErrorCode.UnknownContract);
            AssertInvalid(EventHireReturn.Reconcile(
                validContracts,
                new[] { new ReturnEntry("r1", "U1", "M-BRAK", 1L, 1L, 0L) }), ErrorCode.UnknownModelForContract);
        }

        [Test]
        public void HandlesMaxLongAndDetectsOverflow()
        {
            var singleMax = EventHireReturn.Reconcile(
                new[] { new Contract("U1", new[] { new IssuedLine("M1", long.MaxValue) }) },
                new[] { new ReturnEntry("r1", "U1", "M1", 10L, long.MaxValue, 0L) });
            Assert.AreEqual(Status.Ok, singleMax.Status);
            Assert.AreEqual(long.MaxValue, singleMax.TotalIssued);
            Assert.AreEqual(long.MaxValue, singleMax.TotalWorkingReturned);
            Assert.AreEqual(0L, singleMax.TotalDamagedReturned);
            Assert.AreEqual(0L, singleMax.TotalMissing);

            var entryOverflow = EventHireReturn.Reconcile(
                new[] { new Contract("U1", new[] { new IssuedLine("M1", long.MaxValue) }) },
                new[] { new ReturnEntry("r1", "U1", "M1", 10L, long.MaxValue, 1L) });
            AssertInvalid(entryOverflow, ErrorCode.Overflow);

            var aggOverflow = EventHireReturn.Reconcile(
                new[]
                {
                    new Contract("U1", new[] { new IssuedLine("M1", long.MaxValue) }),
                    new Contract("U2", new[] { new IssuedLine("M1", 1L) })
                },
                Array.Empty<ReturnEntry>());
            AssertInvalid(aggOverflow, ErrorCode.Overflow);

            var surplusNotOverflow = EventHireReturn.Reconcile(
                new[] { new Contract("U1", new[] { new IssuedLine("M1", 5L) }) },
                new[] { new ReturnEntry("r1", "U1", "M1", 10L, long.MaxValue, 0L) });
            AssertInvalid(surplusNotOverflow, ErrorCode.SurplusReturned);
        }

        [Test]
        public void SameMinuteAndCaseSensitiveIdsFollowOrdinalOrder()
        {
            var contracts = new[]
            {
                new Contract("U-a", new[] { new IssuedLine("M1", 10L) }),
                new Contract("U-B", new[] { new IssuedLine("M1", 10L) }),
                new Contract("U-A", new[] { new IssuedLine("M1", 10L) })
            };
            var returns = new[]
            {
                new ReturnEntry("R-a", "U-A", "M1", 1440L, 1L, 0L),
                new ReturnEntry("R-B", "U-A", "M1", 1440L, 2L, 0L),
                new ReturnEntry("R-A", "U-A", "M1", 1440L, 3L, 0L)
            };

            var res = EventHireReturn.Reconcile(contracts, returns);
            Assert.AreEqual(Status.Ok, res.Status);

            Assert.AreEqual("U-A", res.Contracts[0].ContractId);
            Assert.AreEqual("U-B", res.Contracts[1].ContractId);
            Assert.AreEqual("U-a", res.Contracts[2].ContractId);

            Assert.AreEqual("R-A", res.Events[0].ReturnId);
            Assert.AreEqual(7L, res.Events[0].LineRemainingAfter);
            Assert.AreEqual("R-B", res.Events[1].ReturnId);
            Assert.AreEqual(5L, res.Events[1].LineRemainingAfter);
            Assert.AreEqual("R-a", res.Events[2].ReturnId);
            Assert.AreEqual(4L, res.Events[2].LineRemainingAfter);
        }

        [Test]
        public void RepeatAndInputPermutationAreDeterministicWithoutMutatingInputs()
        {
            var linesU1 = new[] { new IssuedLine("STOL", 8L), new IssuedLine("KRZ", 20L) };
            var contracts = new[]
            {
                new Contract("U1", linesU1),
                new Contract("U2", new[] { new IssuedLine("KRZ", 10L) })
            };
            var returns = new[]
            {
                new ReturnEntry("r3", "U1", "KRZ", 60L, 5L, 2L),
                new ReturnEntry("r1", "U1", "KRZ", 30L, 10L, 0L),
                new ReturnEntry("r2", "U2", "KRZ", 30L, 9L, 1L)
            };
            var permutedReturns = new[] { returns[2], returns[0], returns[1] };

            var origContracts = (Contract[])contracts.Clone();
            var origLinesU1 = (IssuedLine[])linesU1.Clone();
            var origReturns = (ReturnEntry[])returns.Clone();

            var first = EventHireReturn.Reconcile(contracts, returns);
            var second = EventHireReturn.Reconcile(contracts, returns);
            var permuted = EventHireReturn.Reconcile(contracts, permutedReturns);

            Assert.AreEqual(Status.Ok, first.Status);
            Assert.AreEqual(first.TotalIssued, second.TotalIssued);
            Assert.AreEqual(first.TotalWorkingReturned, second.TotalWorkingReturned);
            Assert.AreEqual(first.TotalDamagedReturned, second.TotalDamagedReturned);
            Assert.AreEqual(first.TotalMissing, second.TotalMissing);
            Assert.AreEqual(first.TotalMissing, permuted.TotalMissing);
            Assert.AreEqual(first.TotalDamagedReturned, permuted.TotalDamagedReturned);

            for (int i = 0; i < first.Events.Count; i++)
            {
                Assert.AreEqual(first.Events[i].ReturnId, second.Events[i].ReturnId);
                Assert.AreEqual(first.Events[i].ReturnId, permuted.Events[i].ReturnId);
                Assert.AreEqual(first.Events[i].LineRemainingAfter, permuted.Events[i].LineRemainingAfter);
            }

            CollectionAssert.AreEqual(origContracts, contracts);
            CollectionAssert.AreEqual(origLinesU1, linesU1);
            CollectionAssert.AreEqual(origReturns, returns);
        }

        private static void AssertLine(
            EventHireReturn.LineBalance actual,
            string contractId,
            string modelId,
            long issued,
            long working,
            long damaged,
            long returnedTotal,
            long missing)
        {
            Assert.AreEqual(contractId, actual.ContractId);
            Assert.AreEqual(modelId, actual.ModelId);
            Assert.AreEqual(issued, actual.Issued);
            Assert.AreEqual(working, actual.WorkingReturned);
            Assert.AreEqual(damaged, actual.DamagedReturned);
            Assert.AreEqual(returnedTotal, actual.ReturnedTotal);
            Assert.AreEqual(missing, actual.Missing);
        }

        private static void AssertInvalid(EventHireReturn.Result result, ErrorCode expected)
        {
            Assert.AreEqual(Status.InvalidData, result.Status);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsNotNull(result.Error);
            Assert.AreEqual(expected, result.Error.Code);
            Assert.AreEqual(0, result.Lines.Count);
        }
    }
}
