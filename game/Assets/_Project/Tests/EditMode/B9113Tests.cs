using System;
using Game.Gameplay;
using NUnit.Framework;
using Contract = Game.Gameplay.EventHireOvertime.Contract;
using Outcome = Game.Gameplay.EventHireOvertime.Outcome;
using Result = Game.Gameplay.EventHireOvertime.Result;
using ReturnEvent = Game.Gameplay.EventHireOvertime.ReturnEvent;
using Settlement = Game.Gameplay.EventHireOvertime.Settlement;
using ValidationError = Game.Gameplay.EventHireOvertime.ValidationError;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional Podlasie event-hire minutes and grosze.
    public sealed class B9113Tests
    {
        [Test]
        public void TypicalLastReturnChargesStartedBlocksAfterTolerance()
        {
            var contracts = new[]
            {
                new Contract("UM-BIAL-01", 1000, 10, 30, 1500, 10000)
            };
            var returns = new[]
            {
                new ReturnEvent("ZW-01", "UM-BIAL-01", 980),
                new ReturnEvent("ZW-02", "UM-BIAL-01", 1055)
            };

            Result result = EventHireOvertime.Calculate(contracts, returns);

            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.AreEqual(ValidationError.None, result.Error);
            Assert.IsNull(result.ErrorDetail);
            Assert.AreEqual(0, result.MissingReturnContractIds.Count);
            Assert.AreEqual(2, result.Returns.Count);
            Assert.AreEqual("ZW-01", result.Returns[0].Id);
            Assert.AreEqual("ZW-02", result.Returns[1].Id);
            Assert.AreEqual(1, result.Settlements.Count);
            // last 1055, due 1000, grace 1010, delay 55, billable 45, blocks 2, fee 3000.
            AssertSettlement(result.Settlements[0], "UM-BIAL-01", "ZW-02", 1055, 1000, 1010, 55, 45, 2, 3000, 3000, false);
            Assert.AreEqual(3000L, result.TotalFeeGrosze);
        }

        [Test]
        public void MinuteBeyondFullBlockStartsNextBlockAfterMidnight()
        {
            var contracts = new[]
            {
                new Contract("UM-NOC-01", 1410, 15, 60, 2000, 50000)
            };

            Result exact = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-EX", "UM-NOC-01", 1485) });
            Assert.AreEqual(Outcome.Settled, exact.Status);
            // 1485 is 00:45 next day; grace ends 1425; billable 60 → exactly one block.
            AssertSettlement(exact.Settlements[0], "UM-NOC-01", "ZW-EX", 1485, 1410, 1425, 75, 60, 1, 2000, 2000, false);
            Assert.AreEqual(2000L, exact.TotalFeeGrosze);

            Result extra = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-EX", "UM-NOC-01", 1486) });
            Assert.AreEqual(Outcome.Settled, extra.Status);
            // 1486 is 00:46; one minute beyond the full block starts the second block.
            AssertSettlement(extra.Settlements[0], "UM-NOC-01", "ZW-EX", 1486, 1410, 1425, 76, 61, 2, 4000, 4000, false);
            Assert.AreEqual(4000L, extra.TotalFeeGrosze);

            Result grace = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-GR", "UM-NOC-01", 1425) });
            AssertSettlement(grace.Settlements[0], "UM-NOC-01", "ZW-GR", 1425, 1410, 1425, 15, 0, 0, 0, 0, false);

            Result firstLate = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-LT", "UM-NOC-01", 1426) });
            AssertSettlement(firstLate.Settlements[0], "UM-NOC-01", "ZW-LT", 1426, 1410, 1425, 16, 1, 1, 2000, 2000, false);
        }

        [Test]
        public void CapLimitsFeeAndOnTimeReturnChargesZero()
        {
            var contracts = new[]
            {
                new Contract("UM-CAP-01", 2000, 0, 20, 4000, 7000)
            };
            Result capped = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-CAP", "UM-CAP-01", 2050) });
            // delay 50, blocks 3, uncapped 12000, cap 7000.
            AssertSettlement(capped.Settlements[0], "UM-CAP-01", "ZW-CAP", 2050, 2000, 2000, 50, 50, 3, 12000, 7000, true);
            Assert.AreEqual(7000L, capped.TotalFeeGrosze);

            Result early = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-OK", "UM-CAP-01", 1990) });
            AssertSettlement(early.Settlements[0], "UM-CAP-01", "ZW-OK", 1990, 2000, 2000, 0, 0, 0, 0, 0, false);
            Assert.AreEqual(0L, early.TotalFeeGrosze);
        }

        [Test]
        public void LastReturnTieBreaksByOrdinalIdAndKeepsEventOrder()
        {
            var contracts = new[]
            {
                new Contract("UM-B", 500, 0, 10, 100, 1000),
                new Contract("UM-A", 800, 5, 15, 200, 1000)
            };
            var returns = new[]
            {
                new ReturnEvent("zw-2", "UM-A", 820),
                new ReturnEvent("ZW-9", "UM-B", 530),
                new ReturnEvent("ZW-1", "UM-B", 530),
                new ReturnEvent("ZW-A", "UM-A", 810)
            };

            Result result = EventHireOvertime.Calculate(contracts, returns);

            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.AreEqual(4, result.Returns.Count);
            Assert.AreEqual("zw-2", result.Returns[0].Id);
            Assert.AreEqual("ZW-9", result.Returns[1].Id);
            Assert.AreEqual("ZW-1", result.Returns[2].Id);
            Assert.AreEqual("ZW-A", result.Returns[3].Id);
            Assert.AreEqual(2, result.Settlements.Count);
            Assert.AreEqual("UM-B", result.Settlements[0].ContractId);
            // Same minute 530: ordinal last ID is ZW-9, not the later event ZW-1.
            Assert.AreEqual("ZW-9", result.Settlements[0].LastReturnId);
            Assert.AreEqual(530L, result.Settlements[0].LastReturnMinute);
            Assert.AreEqual(3L, result.Settlements[0].Blocks);
            Assert.AreEqual(300L, result.Settlements[0].FeeGrosze);
            Assert.AreEqual("UM-A", result.Settlements[1].ContractId);
            Assert.AreEqual("zw-2", result.Settlements[1].LastReturnId);
            Assert.AreEqual(1L, result.Settlements[1].Blocks);
            Assert.AreEqual(200L, result.Settlements[1].FeeGrosze);
            Assert.AreEqual(500L, result.TotalFeeGrosze);
        }

        [Test]
        public void MissingReturnIsNoSolutionAndInvalidDataIsDistinct()
        {
            var contracts = new[]
            {
                new Contract("UM-OK", 100, 0, 10, 50, 200),
                new Contract("UM-BRAK", 100, 0, 10, 50, 200)
            };
            Result missing = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-OK", "UM-OK", 130) });
            Assert.AreEqual(Outcome.NoSolution, missing.Status);
            Assert.AreEqual(ValidationError.None, missing.Error);
            Assert.IsNotNull(missing.ErrorDetail);
            Assert.AreEqual(0, missing.Settlements.Count);
            Assert.AreEqual(1, missing.Returns.Count);
            Assert.AreEqual(1, missing.MissingReturnContractIds.Count);
            Assert.AreEqual("UM-BRAK", missing.MissingReturnContractIds[0]);
            Assert.AreEqual(0L, missing.TotalFeeGrosze);

            Result empty = EventHireOvertime.Calculate(
                Array.Empty<Contract>(),
                Array.Empty<ReturnEvent>());
            Assert.AreEqual(Outcome.NoSolution, empty.Status);
            Assert.AreEqual(0, empty.MissingReturnContractIds.Count);

            AssertInvalid(EventHireOvertime.Calculate(null, Array.Empty<ReturnEvent>()), ValidationError.NullInput);
            AssertInvalid(EventHireOvertime.Calculate(contracts, null), ValidationError.NullInput);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract(" UM-OK", 100, 0, 10, 50, 200) },
                    Array.Empty<ReturnEvent>()),
                ValidationError.InvalidContract);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", -1, 0, 10, 50, 200) },
                    Array.Empty<ReturnEvent>()),
                ValidationError.InvalidContract);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, -1, 10, 50, 200) },
                    Array.Empty<ReturnEvent>()),
                ValidationError.InvalidContract);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, 0, 0, 50, 200) },
                    Array.Empty<ReturnEvent>()),
                ValidationError.InvalidContract);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, 0, 10, -1, 200) },
                    Array.Empty<ReturnEvent>()),
                ValidationError.InvalidContract);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, 0, 10, 50, -1) },
                    Array.Empty<ReturnEvent>()),
                ValidationError.InvalidContract);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[]
                    {
                        new Contract("UM-OK", 100, 0, 10, 50, 200),
                        new Contract("UM-OK", 120, 0, 10, 50, 200)
                    },
                    Array.Empty<ReturnEvent>()),
                ValidationError.DuplicateContractId);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, 0, 10, 50, 200) },
                    new[] { new ReturnEvent("ZW-OK ", "UM-OK", 110) }),
                ValidationError.InvalidReturn);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, 0, 10, 50, 200) },
                    new[] { new ReturnEvent("ZW-OK", "UM-OK", -3) }),
                ValidationError.InvalidReturn);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, 0, 10, 50, 200) },
                    new[]
                    {
                        new ReturnEvent("ZW-OK", "UM-OK", 110),
                        new ReturnEvent("ZW-OK", "UM-OK", 120)
                    }),
                ValidationError.DuplicateReturnId);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", 100, 0, 10, 50, 200) },
                    new[] { new ReturnEvent("ZW-OK", "UM-INNA", 110) }),
                ValidationError.UnknownContract);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[] { new Contract("UM-OK", long.MaxValue, 1, 10, 50, 200) },
                    new[] { new ReturnEvent("ZW-OK", "UM-OK", 110) }),
                ValidationError.ArithmeticOverflow);
            AssertInvalid(
                EventHireOvertime.Calculate(
                    new[]
                    {
                        new Contract("UM-1", 0, 0, 1, long.MaxValue, long.MaxValue),
                        new Contract("UM-2", 0, 0, 1, long.MaxValue, long.MaxValue)
                    },
                    new[]
                    {
                        new ReturnEvent("ZW-1", "UM-1", 1),
                        new ReturnEvent("ZW-2", "UM-2", 1)
                    }),
                ValidationError.ArithmeticOverflow);
        }

        [Test]
        public void ProductOverflowStillAppliesCapWithoutCorruptingTotal()
        {
            var contracts = new[]
            {
                new Contract("UM-MAX", 0, 0, 1, long.MaxValue, 2500)
            };
            Result result = EventHireOvertime.Calculate(
                contracts,
                new[] { new ReturnEvent("ZW-MAX", "UM-MAX", 3) });
            Assert.AreEqual(Outcome.Settled, result.Status);
            Assert.AreEqual(3L, result.Settlements[0].Blocks);
            Assert.AreEqual(2500L, result.Settlements[0].FeeGrosze);
            Assert.IsTrue(result.Settlements[0].Capped);
            Assert.AreEqual(2500L, result.TotalFeeGrosze);
        }

        [Test]
        public void RepeatedCallsAreDeterministicAndDoNotMutateInputs()
        {
            var contracts = new[]
            {
                new Contract("UM-DET", 1410, 15, 60, 2000, 3500)
            };
            var returns = new[]
            {
                new ReturnEvent("ZW-B", "UM-DET", 1486),
                new ReturnEvent("ZW-A", "UM-DET", 1400)
            };
            var contractSnapshot = (Contract[])contracts.Clone();
            var returnSnapshot = (ReturnEvent[])returns.Clone();

            Result first = EventHireOvertime.Calculate(contracts, returns);
            Result second = EventHireOvertime.Calculate(contracts, returns);

            Assert.AreEqual(Outcome.Settled, first.Status);
            Assert.AreEqual("ZW-B", first.Settlements[0].LastReturnId);
            Assert.AreEqual(2L, first.Settlements[0].Blocks);
            Assert.AreEqual(3500L, first.Settlements[0].FeeGrosze);
            Assert.IsTrue(first.Settlements[0].Capped);
            Assert.AreEqual(first.Status, second.Status);
            Assert.AreEqual(first.TotalFeeGrosze, second.TotalFeeGrosze);
            Assert.AreEqual(first.Settlements.Count, second.Settlements.Count);
            Assert.AreEqual(first.Settlements[0], second.Settlements[0]);
            Assert.AreEqual(first.Returns.Count, second.Returns.Count);
            Assert.AreEqual(first.Returns[0], second.Returns[0]);
            Assert.AreEqual(first.Returns[1], second.Returns[1]);
            CollectionAssert.AreEqual(contractSnapshot, contracts);
            CollectionAssert.AreEqual(returnSnapshot, returns);
        }

        private static void AssertInvalid(Result result, ValidationError expectedError)
        {
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(expectedError, result.Error);
            Assert.IsNotNull(result.ErrorDetail);
            Assert.AreEqual(0, result.Settlements.Count);
            Assert.AreEqual(0, result.Returns.Count);
            Assert.AreEqual(0, result.MissingReturnContractIds.Count);
            Assert.AreEqual(0L, result.TotalFeeGrosze);
        }

        private static void AssertSettlement(
            Settlement actual,
            string contractId,
            string lastReturnId,
            long lastReturnMinute,
            long dueMinute,
            long graceEndMinute,
            long delayMinutes,
            long billableMinutes,
            long blocks,
            long uncappedGrosze,
            long feeGrosze,
            bool capped)
        {
            Assert.AreEqual(contractId, actual.ContractId);
            Assert.AreEqual(lastReturnId, actual.LastReturnId);
            Assert.AreEqual(lastReturnMinute, actual.LastReturnMinute);
            Assert.AreEqual(dueMinute, actual.DueMinute);
            Assert.AreEqual(graceEndMinute, actual.GraceEndMinute);
            Assert.AreEqual(delayMinutes, actual.DelayMinutes);
            Assert.AreEqual(billableMinutes, actual.BillableMinutes);
            Assert.AreEqual(blocks, actual.Blocks);
            Assert.AreEqual(uncappedGrosze, actual.UncappedGrosze);
            Assert.AreEqual(feeGrosze, actual.FeeGrosze);
            Assert.AreEqual(capped, actual.Capped);
        }
    }
}
