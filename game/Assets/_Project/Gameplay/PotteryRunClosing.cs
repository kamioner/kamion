using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Daily workshop settlement for a palletized pottery kiln run.
    /// Paid trips and fee refunds are summed separately from booking minutes
    /// in the half-open window [day * 1440, (day + 1) * 1440).
    /// A refund booked after midnight reduces the new day's balance, which may be negative.
    /// </summary>
    public static class PotteryRunClosing
    {
        public const long MinutesPerDay = 1440;

        public enum Kind { PaidTrip, Refund }

        public enum Outcome { Blocked, InvalidData, Infeasible, Closed }

        public readonly struct Operation
        {
            public readonly string Id;
            public readonly string WorkshopId;
            public readonly Kind Type;
            public readonly long AmountGrosze;
            public readonly long BookedMinute;
            public readonly string OriginalId;

            public Operation(string id, string workshopId, Kind type, long amountGrosze,
                long bookedMinute, string originalId = null)
            {
                Id = id;
                WorkshopId = workshopId;
                Type = type;
                AmountGrosze = amountGrosze;
                BookedMinute = bookedMinute;
                OriginalId = originalId;
            }
        }

        public sealed class WorkshopRow
        {
            public string WorkshopId { get; }
            public long PaidGrosze { get; }
            public long RefundGrosze { get; }
            public long BalanceGrosze { get; }
            public IReadOnlyList<string> PaidIds { get; }
            public IReadOnlyList<string> RefundIds { get; }

            internal WorkshopRow(string workshopId, long paidGrosze, long refundGrosze,
                List<string> paidIds, List<string> refundIds)
            {
                WorkshopId = workshopId;
                PaidGrosze = paidGrosze;
                RefundGrosze = refundGrosze;
                BalanceGrosze = paidGrosze - refundGrosze;
                PaidIds = paidIds.AsReadOnly();
                RefundIds = refundIds.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public long Day { get; }
            public IReadOnlyList<WorkshopRow> Workshops { get; }
            public long PaidGrosze { get; }
            public long RefundGrosze { get; }
            public long BalanceGrosze { get; }

            internal Report(long day, List<WorkshopRow> workshops,
                long paidGrosze, long refundGrosze)
            {
                Day = day;
                Workshops = workshops.AsReadOnly();
                PaidGrosze = paidGrosze;
                RefundGrosze = refundGrosze;
                BalanceGrosze = paidGrosze - refundGrosze;
            }
        }

        public readonly struct CloseResult
        {
            public readonly CargoFit.Verdict Fit;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Outcome Status;
            public readonly Report Report;
            public readonly string FailureId;

            internal CloseResult(CargoFit.Verdict fit,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status, Report report, string failureId)
            {
                Fit = fit;
                MissingFeatures = missingFeatures;
                Status = status;
                Report = report;
                FailureId = failureId;
            }
        }

        // CargoFit.Check runs before any other input inspection.
        // Unknown and Incompatible return the verdict without a report.
        // Malformed definitions, ranges, references and overflow yield InvalidData.
        // A well-formed refund that cannot be applied in booking order yields Infeasible.
        // Input lists are never mutated. Remaining ties use ordinal IDs.
        public static CloseResult Close(
            CargoFit.Feature? declared, long day,
            IReadOnlyList<string> workshops, IReadOnlyList<Operation> operations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new CloseResult(fit.Status, fit.Missing, Outcome.Blocked, null, null);

            if (day < 0 || day > long.MaxValue / MinutesPerDay ||
                workshops == null || operations == null)
                return Fail(fit, Outcome.InvalidData, null);

            var known = new HashSet<string>(StringComparer.Ordinal);
            var workshopOrder = new List<string>(workshops.Count);
            for (int i = 0; i < workshops.Count; i++)
            {
                string id = workshops[i];
                if (!ValidId(id) || !known.Add(id))
                    return Fail(fit, Outcome.InvalidData, id);
                workshopOrder.Add(id);
            }
            workshopOrder.Sort(StringComparer.Ordinal);

            var byId = new Dictionary<string, Operation>(operations.Count, StringComparer.Ordinal);
            var ordered = new Operation[operations.Count];
            for (int i = 0; i < operations.Count; i++)
            {
                Operation op = operations[i];
                if (!ValidId(op.Id) || !ValidId(op.WorkshopId) || !known.Contains(op.WorkshopId) ||
                    op.AmountGrosze <= 0 || op.BookedMinute < 0 ||
                    (op.Type != Kind.PaidTrip && op.Type != Kind.Refund) ||
                    byId.ContainsKey(op.Id))
                    return Fail(fit, Outcome.InvalidData, op.Id);

                if (op.Type == Kind.PaidTrip)
                {
                    if (!string.IsNullOrEmpty(op.OriginalId))
                        return Fail(fit, Outcome.InvalidData, op.Id);
                }
                else if (!ValidId(op.OriginalId))
                    return Fail(fit, Outcome.InvalidData, op.Id);

                byId.Add(op.Id, op);
                ordered[i] = op;
            }

            for (int i = 0; i < ordered.Length; i++)
            {
                Operation op = ordered[i];
                if (op.Type != Kind.Refund) continue;
                if (!byId.TryGetValue(op.OriginalId, out var original) ||
                    original.Type != Kind.PaidTrip ||
                    !string.Equals(original.WorkshopId, op.WorkshopId, StringComparison.Ordinal))
                    return Fail(fit, Outcome.InvalidData, op.Id);
            }

            Array.Sort(ordered, CompareOperations);

            var remaining = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < ordered.Length; i++)
            {
                Operation op = ordered[i];
                if (op.Type == Kind.PaidTrip)
                {
                    remaining.Add(op.Id, op.AmountGrosze);
                    continue;
                }

                if (!remaining.TryGetValue(op.OriginalId, out long left) || op.AmountGrosze > left)
                    return Fail(fit, Outcome.Infeasible, op.Id);
                remaining[op.OriginalId] = left - op.AmountGrosze;
            }

            var paid = new Dictionary<string, long>(StringComparer.Ordinal);
            var refund = new Dictionary<string, long>(StringComparer.Ordinal);
            var paidIds = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var refundIds = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            for (int i = 0; i < workshopOrder.Count; i++)
            {
                string id = workshopOrder[i];
                paid[id] = 0;
                refund[id] = 0;
                paidIds[id] = new List<string>();
                refundIds[id] = new List<string>();
            }

            try
            {
                checked
                {
                    for (int i = 0; i < ordered.Length; i++)
                    {
                        Operation op = ordered[i];
                        if (op.BookedMinute / MinutesPerDay != day) continue;
                        if (op.Type == Kind.PaidTrip)
                        {
                            paid[op.WorkshopId] += op.AmountGrosze;
                            paidIds[op.WorkshopId].Add(op.Id);
                        }
                        else
                        {
                            refund[op.WorkshopId] += op.AmountGrosze;
                            refundIds[op.WorkshopId].Add(op.Id);
                        }
                    }

                    var rows = new List<WorkshopRow>(workshopOrder.Count);
                    long totalPaid = 0, totalRefund = 0;
                    for (int i = 0; i < workshopOrder.Count; i++)
                    {
                        string id = workshopOrder[i];
                        rows.Add(new WorkshopRow(id, paid[id], refund[id], paidIds[id], refundIds[id]));
                        totalPaid += paid[id];
                        totalRefund += refund[id];
                    }

                    return new CloseResult(fit.Status, fit.Missing, Outcome.Closed,
                        new Report(day, rows, totalPaid, totalRefund), null);
                }
            }
            catch (OverflowException)
            {
                return Fail(fit, Outcome.InvalidData, null);
            }
        }

        private static CloseResult Fail(
            (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing) fit,
            Outcome status, string failureId) =>
            new CloseResult(fit.Status, fit.Missing, status, null, failureId);

        private static int CompareOperations(Operation a, Operation b)
        {
            int minute = a.BookedMinute.CompareTo(b.BookedMinute);
            return minute != 0 ? minute : string.CompareOrdinal(a.Id, b.Id);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
