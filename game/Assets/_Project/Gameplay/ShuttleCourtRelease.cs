using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleCourtRelease
    {
        public readonly struct Court
        {
            public readonly string Id;
            public readonly IReadOnlyList<(string CategoryId, long Required)> Requirements;

            public Court(string id, IReadOnlyList<(string CategoryId, long Required)> requirements)
            {
                Id = id;
                Requirements = requirements;
            }
        }

        public readonly struct Receipt
        {
            public readonly string Id, CourtId;
            public readonly long Minute;
            public readonly IReadOnlyList<(string CategoryId, long Quantity)> Lines;

            public Receipt(string id, string courtId, long minute,
                IReadOnlyList<(string CategoryId, long Quantity)> lines)
            {
                Id = id;
                CourtId = courtId;
                Minute = minute;
                Lines = lines;
            }
        }

        public sealed class Shortage
        {
            public readonly string CourtId;
            public readonly IReadOnlyList<(string CategoryId, long Missing)> Categories;

            internal Shortage(string courtId, List<(string CategoryId, long Missing)> categories)
            {
                CourtId = courtId;
                Categories = categories.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string CourtId, long Minute)> Ready { get; }
            public IReadOnlyList<Shortage> Pending { get; }

            internal Result(List<(string CourtId, long Minute)> ready, List<Shortage> pending)
            {
                Ready = ready.AsReadOnly();
                Pending = pending.AsReadOnly();
            }
        }

        private sealed class CourtState
        {
            public readonly Dictionary<string, long> Remaining;
            public long? ReadyMinute;

            public CourtState(Dictionary<string, long> remaining)
            {
                Remaining = remaining;
            }

            public bool Complete
            {
                get
                {
                    foreach (var pair in Remaining)
                        if (pair.Value > 0) return false;
                    return Remaining.Count > 0;
                }
            }
        }

        // Partial receipts accumulate per court. Invalid data throws after the cargo gate.
        // Unready courts are a valid outcome and list remaining category shortages.
        public static (CargoFit.Verdict Status, Result Output) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Court> courts, IReadOnlyList<Receipt> receipts)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (courts == null) throw new ArgumentNullException(nameof(courts));
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            var states = new Dictionary<string, CourtState>(StringComparer.Ordinal);
            foreach (var court in courts)
            {
                if (string.IsNullOrWhiteSpace(court.Id) || states.ContainsKey(court.Id) ||
                    court.Requirements == null || court.Requirements.Count == 0)
                    throw new ArgumentException("Expected unique court ID and nonempty requirements.", nameof(courts));

                var remaining = new Dictionary<string, long>(StringComparer.Ordinal);
                foreach (var need in court.Requirements)
                {
                    if (string.IsNullOrWhiteSpace(need.CategoryId) || need.Required <= 0 ||
                        remaining.ContainsKey(need.CategoryId))
                        throw new ArgumentException("Expected unique category IDs and positive demand.", nameof(courts));
                    remaining.Add(need.CategoryId, need.Required);
                }
                states.Add(court.Id, new CourtState(remaining));
            }

            var receiptIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[receipts.Count];
            for (int i = 0; i < receipts.Count; i++)
            {
                var receipt = receipts[i];
                if (string.IsNullOrWhiteSpace(receipt.Id) || !receiptIds.Add(receipt.Id) ||
                    string.IsNullOrWhiteSpace(receipt.CourtId) || !states.ContainsKey(receipt.CourtId) ||
                    receipt.Minute < 0 || receipt.Lines == null || receipt.Lines.Count == 0)
                    throw new ArgumentException("Invalid receipt header.", nameof(receipts));

                var seen = new HashSet<string>(StringComparer.Ordinal);
                var state = states[receipt.CourtId];
                foreach (var line in receipt.Lines)
                {
                    if (string.IsNullOrWhiteSpace(line.CategoryId) || line.Quantity <= 0 ||
                        !seen.Add(line.CategoryId) || !state.Remaining.ContainsKey(line.CategoryId))
                        throw new ArgumentException("Invalid receipt line.", nameof(receipts));
                }
                order[i] = i;
            }

            Array.Sort(order, (a, b) =>
            {
                int time = receipts[a].Minute.CompareTo(receipts[b].Minute);
                return time != 0 ? time : string.CompareOrdinal(receipts[a].Id, receipts[b].Id);
            });

            foreach (int index in order)
            {
                var receipt = receipts[index];
                var state = states[receipt.CourtId];
                foreach (var line in receipt.Lines)
                {
                    long left = state.Remaining[line.CategoryId];
                    // Count down so surplus, even long.MaxValue, cannot overflow.
                    state.Remaining[line.CategoryId] = line.Quantity >= left ? 0L : left - line.Quantity;
                }
                if (state.ReadyMinute == null && state.Complete)
                    state.ReadyMinute = receipt.Minute;
            }

            var ready = new List<(string CourtId, long Minute)>();
            var pending = new List<Shortage>();
            foreach (var court in courts)
            {
                var state = states[court.Id];
                if (state.ReadyMinute.HasValue)
                {
                    ready.Add((court.Id, state.ReadyMinute.Value));
                    continue;
                }

                var missing = new List<(string CategoryId, long Missing)>();
                foreach (var pair in state.Remaining)
                    if (pair.Value > 0) missing.Add((pair.Key, pair.Value));
                missing.Sort((a, b) => string.CompareOrdinal(a.CategoryId, b.CategoryId));
                pending.Add(new Shortage(court.Id, missing));
            }

            ready.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute) : string.CompareOrdinal(a.CourtId, b.CourtId));
            pending.Sort((a, b) => string.CompareOrdinal(a.CourtId, b.CourtId));
            return (status, new Result(ready, pending));
        }
    }
}
