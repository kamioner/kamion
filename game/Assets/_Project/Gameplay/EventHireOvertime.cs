using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Charges a started-block overtime fee from the last return of each hire contract.
    /// Tolerance is subtracted from delay against the due minute; the contract cap is applied.
    /// A minute beyond a full block starts the next block, including across midnight
    /// on the continuous integer simulation-minute axis.
    /// Units: integer minutes and grosze. Pure standard-library C# with no other-card dependencies.
    /// </summary>
    public static class EventHireOvertime
    {
        public enum Outcome
        {
            Settled = 0,
            NoSolution = 1,
            InvalidData = 2
        }

        public enum ValidationError
        {
            None = 0,
            NullInput = 1,
            InvalidContract = 2,
            DuplicateContractId = 3,
            InvalidReturn = 4,
            DuplicateReturnId = 5,
            UnknownContract = 6,
            ArithmeticOverflow = 7
        }

        public readonly struct Contract
        {
            public readonly string Id;
            public readonly long DueMinute;
            public readonly long ToleranceMinutes;
            public readonly long BlockMinutes;
            public readonly long RateGrosze;
            public readonly long CapGrosze;

            public Contract(
                string id,
                long dueMinute,
                long toleranceMinutes,
                long blockMinutes,
                long rateGrosze,
                long capGrosze)
            {
                Id = id;
                DueMinute = dueMinute;
                ToleranceMinutes = toleranceMinutes;
                BlockMinutes = blockMinutes;
                RateGrosze = rateGrosze;
                CapGrosze = capGrosze;
            }
        }

        public readonly struct ReturnEvent
        {
            public readonly string Id;
            public readonly string ContractId;
            public readonly long Minute;

            public ReturnEvent(string id, string contractId, long minute)
            {
                Id = id;
                ContractId = contractId;
                Minute = minute;
            }
        }

        public readonly struct Settlement
        {
            public readonly string ContractId;
            public readonly string LastReturnId;
            public readonly long LastReturnMinute;
            public readonly long DueMinute;
            public readonly long GraceEndMinute;
            public readonly long DelayMinutes;
            public readonly long BillableMinutes;
            public readonly long Blocks;
            public readonly long UncappedGrosze;
            public readonly long FeeGrosze;
            public readonly bool Capped;

            internal Settlement(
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
                ContractId = contractId;
                LastReturnId = lastReturnId;
                LastReturnMinute = lastReturnMinute;
                DueMinute = dueMinute;
                GraceEndMinute = graceEndMinute;
                DelayMinutes = delayMinutes;
                BillableMinutes = billableMinutes;
                Blocks = blocks;
                UncappedGrosze = uncappedGrosze;
                FeeGrosze = feeGrosze;
                Capped = capped;
            }
        }

        public sealed class Result
        {
            public readonly Outcome Status;
            public readonly ValidationError Error;
            public readonly string ErrorDetail;
            public readonly IReadOnlyList<Settlement> Settlements;
            public readonly IReadOnlyList<ReturnEvent> Returns;
            public readonly IReadOnlyList<string> MissingReturnContractIds;
            public readonly long TotalFeeGrosze;

            private Result(
                Outcome status,
                ValidationError error,
                string errorDetail,
                IReadOnlyList<Settlement> settlements,
                IReadOnlyList<ReturnEvent> returns,
                IReadOnlyList<string> missingReturnContractIds,
                long totalFeeGrosze)
            {
                Status = status;
                Error = error;
                ErrorDetail = errorDetail;
                Settlements = settlements;
                Returns = returns;
                MissingReturnContractIds = missingReturnContractIds;
                TotalFeeGrosze = totalFeeGrosze;
            }

            internal static Result Settled(
                List<Settlement> settlements,
                List<ReturnEvent> returns,
                long totalFeeGrosze)
            {
                return new Result(
                    Outcome.Settled,
                    ValidationError.None,
                    null,
                    settlements.AsReadOnly(),
                    returns.AsReadOnly(),
                    Array.Empty<string>(),
                    totalFeeGrosze);
            }

            internal static Result NoSolution(
                string detail,
                List<ReturnEvent> returns,
                List<string> missingReturnContractIds)
            {
                return new Result(
                    Outcome.NoSolution,
                    ValidationError.None,
                    detail,
                    Array.Empty<Settlement>(),
                    returns.AsReadOnly(),
                    missingReturnContractIds.AsReadOnly(),
                    0);
            }

            internal static Result Invalid(ValidationError error, string detail)
            {
                return new Result(
                    Outcome.InvalidData,
                    error,
                    detail,
                    Array.Empty<Settlement>(),
                    Array.Empty<ReturnEvent>(),
                    Array.Empty<string>(),
                    0);
            }
        }

        /// <summary>
        /// Settles overtime for every contract from its last return.
        /// Never mutates input collections. Returns keep input event order.
        /// Last-return ties on the same minute break by Return Id ordinal.
        /// Missing-return contract IDs are listed ordinal.
        /// </summary>
        public static Result Calculate(
            IReadOnlyList<Contract> contracts,
            IReadOnlyList<ReturnEvent> returns)
        {
            if (contracts == null)
                return Result.Invalid(ValidationError.NullInput, "Contracts list is null.");
            if (returns == null)
                return Result.Invalid(ValidationError.NullInput, "Returns list is null.");

            var contractIndexById = new Dictionary<string, int>(contracts.Count, StringComparer.Ordinal);
            for (int i = 0; i < contracts.Count; i++)
            {
                Contract contract = contracts[i];
                if (!IsValidId(contract.Id) ||
                    contract.DueMinute < 0 ||
                    contract.ToleranceMinutes < 0 ||
                    contract.BlockMinutes <= 0 ||
                    contract.RateGrosze < 0 ||
                    contract.CapGrosze < 0)
                {
                    return Result.Invalid(
                        ValidationError.InvalidContract,
                        "Contract requires a trimmed ID, DueMinute >= 0, ToleranceMinutes >= 0, BlockMinutes > 0, RateGrosze >= 0 and CapGrosze >= 0.");
                }

                if (contract.DueMinute > long.MaxValue - contract.ToleranceMinutes)
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "DueMinute + ToleranceMinutes overflow for contract: " + contract.Id);
                }

                if (contractIndexById.ContainsKey(contract.Id))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateContractId,
                        "Duplicate contract ID: " + contract.Id);
                }

                contractIndexById.Add(contract.Id, i);
            }

            var returnIds = new HashSet<string>(StringComparer.Ordinal);
            var copiedReturns = new List<ReturnEvent>(returns.Count);
            var lastIndexByContract = new int[contracts.Count];
            for (int i = 0; i < lastIndexByContract.Length; i++)
                lastIndexByContract[i] = -1;

            for (int i = 0; i < returns.Count; i++)
            {
                ReturnEvent item = returns[i];
                if (!IsValidId(item.Id) || !IsValidId(item.ContractId) || item.Minute < 0)
                {
                    return Result.Invalid(
                        ValidationError.InvalidReturn,
                        "Return requires trimmed IDs and Minute >= 0.");
                }

                if (!returnIds.Add(item.Id))
                {
                    return Result.Invalid(
                        ValidationError.DuplicateReturnId,
                        "Duplicate return ID: " + item.Id);
                }

                if (!contractIndexById.TryGetValue(item.ContractId, out int contractIndex))
                {
                    return Result.Invalid(
                        ValidationError.UnknownContract,
                        "Return references unknown contract: " + item.ContractId);
                }

                copiedReturns.Add(item);

                int previous = lastIndexByContract[contractIndex];
                if (previous < 0 || IsLaterReturn(item, copiedReturns[previous]))
                    lastIndexByContract[contractIndex] = copiedReturns.Count - 1;
            }

            var missing = new List<string>();
            for (int i = 0; i < contracts.Count; i++)
            {
                if (lastIndexByContract[i] < 0)
                    missing.Add(contracts[i].Id);
            }

            if (contracts.Count == 0 || missing.Count > 0)
            {
                missing.Sort(StringComparer.Ordinal);
                string detail = contracts.Count == 0
                    ? "No contract is available to identify a last return."
                    : "At least one contract has no return, so its last return cannot be identified.";
                return Result.NoSolution(detail, copiedReturns, missing);
            }

            var settlements = new List<Settlement>(contracts.Count);
            long total = 0;
            for (int i = 0; i < contracts.Count; i++)
            {
                Contract contract = contracts[i];
                ReturnEvent last = copiedReturns[lastIndexByContract[i]];
                long graceEnd = contract.DueMinute + contract.ToleranceMinutes;
                long delay = last.Minute > contract.DueMinute
                    ? last.Minute - contract.DueMinute
                    : 0;
                long billable = last.Minute > graceEnd
                    ? last.Minute - graceEnd
                    : 0;
                long blocks = billable == 0
                    ? 0
                    : 1 + (billable - 1) / contract.BlockMinutes;

                if (!TryFee(blocks, contract.RateGrosze, contract.CapGrosze,
                    out long uncapped, out long fee, out bool capped))
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "Overtime fee overflow for contract: " + contract.Id);
                }

                if (total > long.MaxValue - fee)
                {
                    return Result.Invalid(
                        ValidationError.ArithmeticOverflow,
                        "Total overtime fee overflow.");
                }

                total += fee;
                settlements.Add(new Settlement(
                    contract.Id,
                    last.Id,
                    last.Minute,
                    contract.DueMinute,
                    graceEnd,
                    delay,
                    billable,
                    blocks,
                    uncapped,
                    fee,
                    capped));
            }

            return Result.Settled(settlements, copiedReturns, total);
        }

        private static bool IsLaterReturn(ReturnEvent candidate, ReturnEvent current)
        {
            if (candidate.Minute != current.Minute)
                return candidate.Minute > current.Minute;
            return StringComparer.Ordinal.Compare(candidate.Id, current.Id) > 0;
        }

        private static bool TryFee(
            long blocks,
            long rateGrosze,
            long capGrosze,
            out long uncappedGrosze,
            out long feeGrosze,
            out bool capped)
        {
            uncappedGrosze = 0;
            feeGrosze = 0;
            capped = false;

            if (blocks == 0 || rateGrosze == 0)
                return true;

            if (rateGrosze > long.MaxValue / blocks)
            {
                // Product exceeds Int64. Cap is always representable, so apply it.
                uncappedGrosze = long.MaxValue;
                feeGrosze = capGrosze;
                capped = true;
                return true;
            }

            uncappedGrosze = blocks * rateGrosze;
            if (uncappedGrosze > capGrosze)
            {
                feeGrosze = capGrosze;
                capped = true;
            }
            else
            {
                feeGrosze = uncappedGrosze;
            }

            return true;
        }

        private static bool IsValidId(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   string.Equals(value, value.Trim(), StringComparison.Ordinal);
        }
    }
}
