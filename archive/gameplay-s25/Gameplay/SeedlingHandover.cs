using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class SeedlingHandover
    {
        public readonly struct Tray
        {
            public readonly string Id;
            public readonly int Loaded;

            public Tray(string id, int loaded) => (Id, Loaded) = (id, loaded);
        }

        // One entry may combine acceptance with a return for one reason.
        public readonly struct Entry
        {
            public readonly string Id, TrayId, Reason;
            public readonly int Accepted, Rejected;

            public Entry(string id, string trayId, int accepted, int rejected = 0, string reason = null)
            {
                Id = id;
                TrayId = trayId;
                Accepted = accepted;
                Rejected = rejected;
                Reason = reason;
            }
        }

        public sealed class Balance
        {
            readonly SortedDictionary<string, int> returns = new SortedDictionary<string, int>(StringComparer.Ordinal);
            public IReadOnlyDictionary<string, int> Returns { get; }
            public int Remaining { get; private set; }
            public int Accepted { get; private set; }
            public int Rejected { get; private set; }

            internal Balance(int loaded)
            {
                Remaining = loaded;
                Returns = new ReadOnlyDictionary<string, int>(returns);
            }

            internal bool TryApply(Entry entry)
            {
                // All counters are bounded by the initial load after this check.
                long total = (long)entry.Accepted + entry.Rejected;
                if (total > Remaining) return false;

                Remaining -= (int)total;
                Accepted += entry.Accepted;
                Rejected += entry.Rejected;
                if (entry.Rejected > 0)
                {
                    returns.TryGetValue(entry.Reason, out int previous);
                    returns[entry.Reason] = previous + entry.Rejected;
                }
                return true;
            }
        }

        public enum Outcome { Completed, InsufficientStock, InvalidData }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyDictionary<string, Balance> Trays { get; }
            public int? FailedEntryIndex { get; }
            public string FailedEntryId { get; }

            internal Result(Outcome status, SortedDictionary<string, Balance> trays = null,
                int? index = null, string id = null)
            {
                Status = status;
                Trays = trays == null ? null : new ReadOnlyDictionary<string, Balance>(trays);
                FailedEntryIndex = index;
                FailedEntryId = id;
            }
        }

        // Invalid input has no balances. A shortage preserves only the prefix before the zero-based index.
        public static (CargoFit.Verdict Fit, Result Operation) Settle(CargoFit.Feature? declared,
            IReadOnlyList<Tray> trays, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);
            if (trays == null || trays.Count == 0 || entries == null)
                return (fit, new Result(Outcome.InvalidData));

            var balances = new SortedDictionary<string, Balance>(StringComparer.Ordinal);
            foreach (var tray in trays)
            {
                if (string.IsNullOrWhiteSpace(tray.Id) || tray.Loaded < 0 || balances.ContainsKey(tray.Id))
                    return (fit, new Result(Outcome.InvalidData));
                balances.Add(tray.Id, new Balance(tray.Loaded));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (string.IsNullOrWhiteSpace(e.Id) || !ids.Add(e.Id) ||
                    string.IsNullOrWhiteSpace(e.TrayId) || !balances.ContainsKey(e.TrayId) ||
                    e.Accepted < 0 || e.Rejected < 0 || (e.Accepted == 0 && e.Rejected == 0) ||
                    (e.Rejected > 0 ? string.IsNullOrWhiteSpace(e.Reason) : e.Reason != null))
                    return (fit, new Result(Outcome.InvalidData, index: i, id: e.Id));
            }

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (!balances[e.TrayId].TryApply(e))
                    return (fit, new Result(Outcome.InsufficientStock, balances, i, e.Id));
            }
            return (fit, new Result(Outcome.Completed, balances));
        }
    }
}
