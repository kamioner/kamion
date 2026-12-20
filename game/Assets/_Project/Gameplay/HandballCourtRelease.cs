using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// For each match court, finds the first continuous simulation minute at which every
    /// required equipment category is available after partial receipts. Unready courts
    /// list remaining category shortages. Receipts keep input order at the same minute;
    /// remaining output ties use ordinal IDs.
    /// </summary>
    public static class HandballCourtRelease
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Evaluated
        }

        public readonly struct Requirement
        {
            public readonly string CategoryId;
            public readonly long Required;

            public Requirement(string categoryId, long required)
            {
                CategoryId = categoryId;
                Required = required;
            }
        }

        public readonly struct Court
        {
            public readonly string Id;
            public readonly IReadOnlyList<Requirement> Requirements;

            public Court(string id, IReadOnlyList<Requirement> requirements)
            {
                Id = id;
                Requirements = requirements;
            }
        }

        public readonly struct ReceiptLine
        {
            public readonly string CategoryId;
            public readonly long Quantity;

            public ReceiptLine(string categoryId, long quantity)
            {
                CategoryId = categoryId;
                Quantity = quantity;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id;
            public readonly string CourtId;
            public readonly long Minute;
            public readonly IReadOnlyList<ReceiptLine> Lines;

            public Receipt(string id, string courtId, long minute, IReadOnlyList<ReceiptLine> lines)
            {
                Id = id;
                CourtId = courtId;
                Minute = minute;
                Lines = lines;
            }
        }

        public readonly struct CategoryShortage : IEquatable<CategoryShortage>
        {
            public readonly string CategoryId;
            public readonly long Missing;

            public CategoryShortage(string categoryId, long missing)
            {
                CategoryId = categoryId;
                Missing = missing;
            }

            public bool Equals(CategoryShortage other)
            {
                return Missing == other.Missing &&
                       string.Equals(CategoryId, other.CategoryId, StringComparison.Ordinal);
            }

            public override bool Equals(object obj)
            {
                return obj is CategoryShortage other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = CategoryId == null ? 0 : StringComparer.Ordinal.GetHashCode(CategoryId);
                    return (hash * 397) ^ Missing.GetHashCode();
                }
            }
        }

        public sealed class ReadyCourt
        {
            public string CourtId { get; }
            public long ReadyMinute { get; }
            public string ClosingReceiptId { get; }
            public IReadOnlyList<string> ClosedCategories { get; }

            internal ReadyCourt(string courtId, long readyMinute, string closingReceiptId,
                List<string> closedCategories)
            {
                CourtId = courtId;
                ReadyMinute = readyMinute;
                ClosingReceiptId = closingReceiptId;
                ClosedCategories = closedCategories.AsReadOnly();
            }
        }

        public sealed class Shortage
        {
            public string CourtId { get; }
            public IReadOnlyList<CategoryShortage> Categories { get; }

            internal Shortage(string courtId, List<CategoryShortage> categories)
            {
                CourtId = courtId;
                Categories = categories.AsReadOnly();
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<ReadyCourt> Ready { get; }
            public IReadOnlyList<Shortage> Pending { get; }
            public bool AllReady => Pending.Count == 0;

            internal Report(List<ReadyCourt> ready, List<Shortage> pending)
            {
                Ready = ready.AsReadOnly();
                Pending = pending.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict FitStatus { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string Error { get; }
            public Report Output { get; }

            internal Result(CargoFit.Verdict fitStatus, IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status, string error, Report output)
            {
                FitStatus = fitStatus;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Error = error;
                Output = output;
            }
        }

        private sealed class CourtState
        {
            public readonly Dictionary<string, long> Remaining;
            public int OutstandingCategories;
            public long? ReadyMinute;
            public string ClosingReceiptId;
            public List<string> ClosedCategories;

            public CourtState(Dictionary<string, long> remaining)
            {
                Remaining = remaining;
                OutstandingCategories = remaining.Count;
            }
        }

        // Evaluates the first continuous simulation minute [ReadyMinute, ...) when each court
        // has every required category available after partial receipts.
        // CargoFit is checked before any input validation; Unknown and Incompatible return FitBlocked with Output = null.
        // Invalid input returns InvalidData with Output = null. Unready courts are valid outcomes listed in Output.Pending.
        // Receipts are applied in ascending Minute order; same-minute ties preserve input event order.
        // Remaining ties (Ready output with equal ReadyMinute, Pending courts, category lists) use Ordinal ID order.
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Court> courts,
            IReadOnlyList<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (courts == null)
                return Invalid("Courts collection is null.");
            if (receipts == null)
                return Invalid("Receipts collection is null.");

            var states = new Dictionary<string, CourtState>(StringComparer.Ordinal);
            for (int i = 0; i < courts.Count; i++)
            {
                var court = courts[i];
                if (!IsValidId(court.Id))
                    return Invalid($"Court at index {i} has an invalid ID.");
                if (states.ContainsKey(court.Id))
                    return Invalid($"Duplicate court ID '{court.Id}'.");
                if (court.Requirements == null || court.Requirements.Count == 0)
                    return Invalid($"Court '{court.Id}' must declare at least one requirement.");

                var remaining = new Dictionary<string, long>(StringComparer.Ordinal);
                for (int j = 0; j < court.Requirements.Count; j++)
                {
                    var req = court.Requirements[j];
                    if (!IsValidId(req.CategoryId))
                        return Invalid($"Court '{court.Id}' requirement at index {j} has an invalid category ID.");
                    if (remaining.ContainsKey(req.CategoryId))
                        return Invalid($"Court '{court.Id}' has duplicate category ID '{req.CategoryId}'.");
                    if (req.Required <= 0)
                        return Invalid($"Court '{court.Id}' category '{req.CategoryId}' must require a positive quantity.");
                    remaining.Add(req.CategoryId, req.Required);
                }

                states.Add(court.Id, new CourtState(remaining));
            }

            var receiptIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[receipts.Count];
            for (int i = 0; i < receipts.Count; i++)
            {
                var receipt = receipts[i];
                if (!IsValidId(receipt.Id))
                    return Invalid($"Receipt at index {i} has an invalid ID.");
                if (!receiptIds.Add(receipt.Id))
                    return Invalid($"Duplicate receipt ID '{receipt.Id}'.");
                if (!IsValidId(receipt.CourtId) || !states.TryGetValue(receipt.CourtId, out var state))
                    return Invalid($"Receipt '{receipt.Id}' references unknown court ID '{receipt.CourtId}'.");
                if (receipt.Minute < 0)
                    return Invalid($"Receipt '{receipt.Id}' has negative minute {receipt.Minute}.");
                if (receipt.Lines == null || receipt.Lines.Count == 0)
                    return Invalid($"Receipt '{receipt.Id}' must contain at least one line.");

                var seenCategories = new HashSet<string>(StringComparer.Ordinal);
                for (int j = 0; j < receipt.Lines.Count; j++)
                {
                    var line = receipt.Lines[j];
                    if (!IsValidId(line.CategoryId))
                        return Invalid($"Receipt '{receipt.Id}' line at index {j} has an invalid category ID.");
                    if (!seenCategories.Add(line.CategoryId))
                        return Invalid($"Receipt '{receipt.Id}' has duplicate category ID '{line.CategoryId}'.");
                    if (!state.Remaining.ContainsKey(line.CategoryId))
                        return Invalid($"Receipt '{receipt.Id}' references unrequired category '{line.CategoryId}' for court '{receipt.CourtId}'.");
                    if (line.Quantity <= 0)
                        return Invalid($"Receipt '{receipt.Id}' category '{line.CategoryId}' must have a positive quantity.");
                }

                order[i] = i;
            }

            // Preserve input event order for receipts sharing the same Minute.
            Array.Sort(order, (a, b) =>
            {
                int time = receipts[a].Minute.CompareTo(receipts[b].Minute);
                return time != 0 ? time : a.CompareTo(b);
            });

            for (int k = 0; k < order.Length; k++)
            {
                var receipt = receipts[order[k]];
                var state = states[receipt.CourtId];
                if (state.ReadyMinute.HasValue)
                    continue;

                List<string> closedNow = null;
                for (int j = 0; j < receipt.Lines.Count; j++)
                {
                    var line = receipt.Lines[j];
                    long left = state.Remaining[line.CategoryId];
                    if (left <= 0)
                        continue;

                    // Count down so surplus deliveries (even long.MaxValue) never overflow.
                    long next = line.Quantity >= left ? 0L : left - line.Quantity;
                    state.Remaining[line.CategoryId] = next;
                    if (next == 0)
                    {
                        state.OutstandingCategories--;
                        if (closedNow == null)
                            closedNow = new List<string>();
                        closedNow.Add(line.CategoryId);
                    }
                }

                if (state.OutstandingCategories == 0)
                {
                    closedNow.Sort(StringComparer.Ordinal);
                    state.ReadyMinute = receipt.Minute;
                    state.ClosingReceiptId = receipt.Id;
                    state.ClosedCategories = closedNow;
                }
            }

            var ready = new List<ReadyCourt>();
            var pending = new List<Shortage>();
            for (int i = 0; i < courts.Count; i++)
            {
                string courtId = courts[i].Id;
                var state = states[courtId];
                if (state.ReadyMinute.HasValue)
                {
                    ready.Add(new ReadyCourt(
                        courtId,
                        state.ReadyMinute.Value,
                        state.ClosingReceiptId,
                        state.ClosedCategories));
                    continue;
                }

                var missing = new List<CategoryShortage>();
                foreach (var pair in state.Remaining)
                {
                    if (pair.Value > 0)
                        missing.Add(new CategoryShortage(pair.Key, pair.Value));
                }

                missing.Sort((a, b) => string.CompareOrdinal(a.CategoryId, b.CategoryId));
                pending.Add(new Shortage(courtId, missing));
            }

            ready.Sort((a, b) =>
            {
                int time = a.ReadyMinute.CompareTo(b.ReadyMinute);
                return time != 0 ? time : string.CompareOrdinal(a.CourtId, b.CourtId);
            });
            pending.Sort((a, b) => string.CompareOrdinal(a.CourtId, b.CourtId));

            return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Evaluated, null,
                new Report(ready, pending));
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static Result Invalid(string error)
        {
            return new Result(CargoFit.Verdict.Compatible, Array.Empty<CargoFit.Feature>(),
                Outcome.InvalidData, error, null);
        }
    }
}
