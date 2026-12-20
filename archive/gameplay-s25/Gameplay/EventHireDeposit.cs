using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Sums deposit deductions for disjoint missing and damaged hire items
    /// from a model price list, then splits the cost into retained deposit,
    /// refund and surcharge. When cost equals the deposit, refund and
    /// surcharge are both zero.
    /// Units: pieces, grosze, and a continuous integer simulation-minute axis.
    /// Pure standard-library C# with no other-card dependencies.
    /// </summary>
    public static class EventHireDeposit
    {
        public enum Status
        {
            Settled = 0,
            InvalidData = 1,
            NoSolution = 2
        }

        public enum ErrorCode
        {
            None = 0,
            NullInput = 1,
            EmptyId = 2,
            InvalidContract = 3,
            DuplicateIssued = 4,
            DuplicateTariff = 5,
            DuplicateFindingId = 6,
            InvalidIssuedQuantity = 7,
            InvalidRate = 8,
            InvalidFindingMinute = 9,
            InvalidFindingQuantity = 10,
            UnknownIssuedModel = 11,
            MissingTariff = 12,
            DisjointViolation = 13,
            Overflow = 14,
            NothingToSettle = 15
        }

        public readonly struct Contract
        {
            public readonly string Id;
            public readonly long DepositGrosze;

            public Contract(string id, long depositGrosze)
            {
                Id = id;
                DepositGrosze = depositGrosze;
            }
        }

        public readonly struct IssuedLine
        {
            public readonly string ModelId;
            public readonly long Quantity;

            public IssuedLine(string modelId, long quantity)
            {
                ModelId = modelId;
                Quantity = quantity;
            }
        }

        public readonly struct Tariff
        {
            public readonly string ModelId;
            public readonly long MissingRateGrosze;
            public readonly long DamageRateGrosze;

            public Tariff(string modelId, long missingRateGrosze, long damageRateGrosze)
            {
                ModelId = modelId;
                MissingRateGrosze = missingRateGrosze;
                DamageRateGrosze = damageRateGrosze;
            }
        }

        public readonly struct Finding
        {
            public readonly string Id;
            public readonly string ModelId;
            public readonly long Minute;
            public readonly long MissingQty;
            public readonly long DamagedQty;

            public Finding(string id, string modelId, long minute, long missingQty, long damagedQty)
            {
                Id = id;
                ModelId = modelId;
                Minute = minute;
                MissingQty = missingQty;
                DamagedQty = damagedQty;
            }
        }

        public sealed class ModelCharge
        {
            public string ModelId { get; }
            public long Issued { get; }
            public long MissingQty { get; }
            public long DamagedQty { get; }
            public long MissingRateGrosze { get; }
            public long DamageRateGrosze { get; }
            public long MissingChargeGrosze { get; }
            public long DamageChargeGrosze { get; }
            public long ChargeGrosze { get; }

            internal ModelCharge(
                string modelId,
                long issued,
                long missingQty,
                long damagedQty,
                long missingRateGrosze,
                long damageRateGrosze,
                long missingChargeGrosze,
                long damageChargeGrosze,
                long chargeGrosze)
            {
                ModelId = modelId;
                Issued = issued;
                MissingQty = missingQty;
                DamagedQty = damagedQty;
                MissingRateGrosze = missingRateGrosze;
                DamageRateGrosze = damageRateGrosze;
                MissingChargeGrosze = missingChargeGrosze;
                DamageChargeGrosze = damageChargeGrosze;
                ChargeGrosze = chargeGrosze;
            }
        }

        public sealed class SettledFinding
        {
            public string FindingId { get; }
            public string ModelId { get; }
            public long Minute { get; }
            public long MissingQty { get; }
            public long DamagedQty { get; }
            public long MissingAfter { get; }
            public long DamagedAfter { get; }

            internal SettledFinding(
                string findingId,
                string modelId,
                long minute,
                long missingQty,
                long damagedQty,
                long missingAfter,
                long damagedAfter)
            {
                FindingId = findingId;
                ModelId = modelId;
                Minute = minute;
                MissingQty = missingQty;
                DamagedQty = damagedQty;
                MissingAfter = missingAfter;
                DamagedAfter = damagedAfter;
            }
        }

        public sealed class Result
        {
            private static readonly IReadOnlyList<ModelCharge> EmptyCharges = Array.Empty<ModelCharge>();
            private static readonly IReadOnlyList<SettledFinding> EmptyFindings = Array.Empty<SettledFinding>();

            public Status Status { get; }
            public ErrorCode Error { get; }
            public string ErrorDetail { get; }
            public string ContractId { get; }
            public long DepositGrosze { get; }
            public long CostGrosze { get; }
            public long RetainedGrosze { get; }
            public long RefundGrosze { get; }
            public long SurchargeGrosze { get; }
            public IReadOnlyList<ModelCharge> Charges { get; }
            public IReadOnlyList<SettledFinding> Findings { get; }
            public bool IsSuccess => Status == Status.Settled;

            private Result(
                Status status,
                ErrorCode error,
                string errorDetail,
                string contractId,
                long depositGrosze,
                long costGrosze,
                long retainedGrosze,
                long refundGrosze,
                long surchargeGrosze,
                IReadOnlyList<ModelCharge> charges,
                IReadOnlyList<SettledFinding> findings)
            {
                Status = status;
                Error = error;
                ErrorDetail = errorDetail;
                ContractId = contractId;
                DepositGrosze = depositGrosze;
                CostGrosze = costGrosze;
                RetainedGrosze = retainedGrosze;
                RefundGrosze = refundGrosze;
                SurchargeGrosze = surchargeGrosze;
                Charges = charges;
                Findings = findings;
            }

            internal static Result Settled(
                string contractId,
                long depositGrosze,
                long costGrosze,
                long retainedGrosze,
                long refundGrosze,
                long surchargeGrosze,
                List<ModelCharge> charges,
                List<SettledFinding> findings)
            {
                return new Result(
                    Status.Settled,
                    ErrorCode.None,
                    null,
                    contractId,
                    depositGrosze,
                    costGrosze,
                    retainedGrosze,
                    refundGrosze,
                    surchargeGrosze,
                    charges.AsReadOnly(),
                    findings.AsReadOnly());
            }

            internal static Result Invalid(ErrorCode code, string detail)
            {
                return new Result(
                    Status.InvalidData,
                    code,
                    detail,
                    null,
                    0L,
                    0L,
                    0L,
                    0L,
                    0L,
                    EmptyCharges,
                    EmptyFindings);
            }

            internal static Result NoSolution(string detail)
            {
                return new Result(
                    Status.NoSolution,
                    ErrorCode.NothingToSettle,
                    detail,
                    null,
                    0L,
                    0L,
                    0L,
                    0L,
                    0L,
                    EmptyCharges,
                    EmptyFindings);
            }
        }

        private sealed class ModelState
        {
            public readonly string ModelId;
            public readonly long Issued;
            public readonly long MissingRateGrosze;
            public readonly long DamageRateGrosze;
            public long MissingQty;
            public long DamagedQty;

            public ModelState(string modelId, long issued, long missingRate, long damageRate)
            {
                ModelId = modelId;
                Issued = issued;
                MissingRateGrosze = missingRate;
                DamageRateGrosze = damageRate;
            }
        }

        /// <summary>
        /// Settles one hire deposit. Input collections are never mutated.
        /// Findings are applied by minute, then finding ID ordinal.
        /// Missing and damaged counts of a model are disjoint: their sum
        /// cannot exceed the issued quantity.
        /// </summary>
        public static Result Settle(
            Contract contract,
            IReadOnlyList<IssuedLine> issued,
            IReadOnlyList<Tariff> tariffs,
            IReadOnlyList<Finding> findings)
        {
            if (issued == null || tariffs == null || findings == null)
                return Result.Invalid(ErrorCode.NullInput, "Issued, tariff and finding lists cannot be null.");

            if (!IsValidId(contract.Id) || contract.DepositGrosze < 0L)
                return Result.Invalid(ErrorCode.InvalidContract, "Contract requires a trimmed ID and DepositGrosze >= 0.");

            if (issued.Count == 0 && findings.Count == 0)
                return Result.NoSolution("No issued hire items are available to settle a deposit.");

            var tariffByModel = new Dictionary<string, Tariff>(tariffs.Count, StringComparer.Ordinal);
            for (int i = 0; i < tariffs.Count; i++)
            {
                Tariff tariff = tariffs[i];
                if (!IsValidId(tariff.ModelId))
                    return Result.Invalid(ErrorCode.EmptyId, "Tariff model ID must be trimmed and nonempty.");
                if (tariff.MissingRateGrosze < 0L || tariff.DamageRateGrosze < 0L)
                    return Result.Invalid(ErrorCode.InvalidRate, "Tariff rates cannot be negative.");
                if (tariffByModel.ContainsKey(tariff.ModelId))
                    return Result.Invalid(ErrorCode.DuplicateTariff, "Duplicate tariff model ID: " + tariff.ModelId);
                tariffByModel.Add(tariff.ModelId, tariff);
            }

            var states = new Dictionary<string, ModelState>(issued.Count, StringComparer.Ordinal);
            for (int i = 0; i < issued.Count; i++)
            {
                IssuedLine line = issued[i];
                if (!IsValidId(line.ModelId))
                    return Result.Invalid(ErrorCode.EmptyId, "Issued model ID must be trimmed and nonempty.");
                if (line.Quantity <= 0L)
                    return Result.Invalid(ErrorCode.InvalidIssuedQuantity, "Issued quantity must be positive.");
                if (states.ContainsKey(line.ModelId))
                    return Result.Invalid(ErrorCode.DuplicateIssued, "Duplicate issued model ID: " + line.ModelId);
                if (!tariffByModel.TryGetValue(line.ModelId, out Tariff tariff))
                    return Result.Invalid(ErrorCode.MissingTariff, "Issued model has no tariff: " + line.ModelId);

                states.Add(line.ModelId, new ModelState(
                    line.ModelId,
                    line.Quantity,
                    tariff.MissingRateGrosze,
                    tariff.DamageRateGrosze));
            }

            var findingIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[findings.Count];
            for (int i = 0; i < findings.Count; i++)
            {
                Finding finding = findings[i];
                if (!IsValidId(finding.Id) || !IsValidId(finding.ModelId))
                    return Result.Invalid(ErrorCode.EmptyId, "Finding requires trimmed nonempty IDs.");
                if (!findingIds.Add(finding.Id))
                    return Result.Invalid(ErrorCode.DuplicateFindingId, "Duplicate finding ID: " + finding.Id);
                if (finding.Minute < 0L)
                    return Result.Invalid(ErrorCode.InvalidFindingMinute, "Finding minute cannot be negative.");
                if (finding.MissingQty < 0L || finding.DamagedQty < 0L)
                    return Result.Invalid(ErrorCode.InvalidFindingQuantity, "Finding quantities cannot be negative.");
                if (finding.MissingQty == 0L && finding.DamagedQty == 0L)
                    return Result.Invalid(ErrorCode.InvalidFindingQuantity, "Finding must report a missing or damaged quantity.");
                if (!TryAdd(finding.MissingQty, finding.DamagedQty, out _))
                    return Result.Invalid(ErrorCode.Overflow, "Finding missing and damaged quantities overflow.");
                if (!states.ContainsKey(finding.ModelId))
                    return Result.Invalid(ErrorCode.UnknownIssuedModel, "Finding references a model that was not issued: " + finding.ModelId);
                order[i] = i;
            }

            Array.Sort(order, (a, b) =>
            {
                int cmp = findings[a].Minute.CompareTo(findings[b].Minute);
                return cmp != 0 ? cmp : string.CompareOrdinal(findings[a].Id, findings[b].Id);
            });

            var settledFindings = new List<SettledFinding>(order.Length);
            for (int i = 0; i < order.Length; i++)
            {
                Finding finding = findings[order[i]];
                ModelState state = states[finding.ModelId];
                if (!TryAdd(state.MissingQty, finding.MissingQty, out long nextMissing) ||
                    !TryAdd(state.DamagedQty, finding.DamagedQty, out long nextDamaged) ||
                    !TryAdd(nextMissing, nextDamaged, out long claimed))
                {
                    return Result.Invalid(ErrorCode.Overflow, "Accumulated missing and damaged quantities overflow.");
                }

                if (claimed > state.Issued)
                {
                    return Result.Invalid(
                        ErrorCode.DisjointViolation,
                        "Missing and damaged quantities overlap or exceed issued pieces for model: " + finding.ModelId);
                }

                state.MissingQty = nextMissing;
                state.DamagedQty = nextDamaged;
                settledFindings.Add(new SettledFinding(
                    finding.Id,
                    finding.ModelId,
                    finding.Minute,
                    finding.MissingQty,
                    finding.DamagedQty,
                    nextMissing,
                    nextDamaged));
            }

            var modelIds = new List<string>(states.Count);
            foreach (var pair in states)
                modelIds.Add(pair.Key);
            modelIds.Sort(StringComparer.Ordinal);

            var charges = new List<ModelCharge>(modelIds.Count);
            long cost = 0L;
            for (int i = 0; i < modelIds.Count; i++)
            {
                ModelState state = states[modelIds[i]];
                if (!TryMul(state.MissingQty, state.MissingRateGrosze, out long missingCharge) ||
                    !TryMul(state.DamagedQty, state.DamageRateGrosze, out long damageCharge) ||
                    !TryAdd(missingCharge, damageCharge, out long modelCharge) ||
                    !TryAdd(cost, modelCharge, out cost))
                {
                    return Result.Invalid(ErrorCode.Overflow, "Deposit deduction overflow.");
                }

                charges.Add(new ModelCharge(
                    state.ModelId,
                    state.Issued,
                    state.MissingQty,
                    state.DamagedQty,
                    state.MissingRateGrosze,
                    state.DamageRateGrosze,
                    missingCharge,
                    damageCharge,
                    modelCharge));
            }

            long retained;
            long refund;
            long surcharge;
            if (cost == contract.DepositGrosze)
            {
                retained = cost;
                refund = 0L;
                surcharge = 0L;
            }
            else if (cost < contract.DepositGrosze)
            {
                retained = cost;
                refund = contract.DepositGrosze - cost;
                surcharge = 0L;
            }
            else
            {
                retained = contract.DepositGrosze;
                refund = 0L;
                surcharge = cost - contract.DepositGrosze;
            }

            return Result.Settled(
                contract.Id,
                contract.DepositGrosze,
                cost,
                retained,
                refund,
                surcharge,
                charges,
                settledFindings);
        }

        private static bool IsValidId(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   string.Equals(value, value.Trim(), StringComparison.Ordinal);
        }

        private static bool TryAdd(long a, long b, out long sum)
        {
            if (a > long.MaxValue - b)
            {
                sum = 0L;
                return false;
            }

            sum = a + b;
            return true;
        }

        private static bool TryMul(long a, long b, out long product)
        {
            if (a == 0L || b == 0L)
            {
                product = 0L;
                return true;
            }

            if (a > long.MaxValue / b)
            {
                product = 0L;
                return false;
            }

            product = a * b;
            return true;
        }
    }
}
