using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveNightLedger
    {
        public enum ActionKind { Load, Issue }
        public enum Outcome { InvalidData, Infeasible, Closed }

        public readonly struct Movement
        {
            public readonly long Minute;
            public readonly string BranchId;
            public readonly string CrateId;
            public readonly ActionKind Kind;

            public Movement(long minute, string branchId, string crateId, ActionKind kind)
            {
                Minute = minute;
                BranchId = branchId;
                CrateId = crateId;
                Kind = kind;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<string> Closing { get; }
            public IReadOnlyList<(string BranchId, int Loaded, int Issued)> Turnover { get; }

            internal Report(SortedSet<string> crates,
                SortedDictionary<string, (int Loaded, int Issued)> totals)
            {
                Closing = new List<string>(crates).AsReadOnly();
                var rows = new List<(string, int, int)>();
                foreach (var pair in totals)
                    rows.Add((pair.Key, pair.Value.Loaded, pair.Value.Issued));
                Turnover = rows.AsReadOnly();
            }
        }

        // Opening is the inventory before the first movement at midnight.
        // The chronological log may include a suffix for subsequent days.
        public static (CargoFit.Verdict Fit, Outcome? Status, Report Result) Close(
            CargoFit.Feature? declared, long midnightMinute, IReadOnlyList<string> opening,
            IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            const int day = 24 * 60;
            if (midnightMinute < 0 || midnightMinute % day != 0 ||
                midnightMinute > long.MaxValue - day || opening == null || movements == null)
                return (fit, Outcome.InvalidData, null);

            var crates = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in opening)
                if (!ValidId(id) || !crates.Add(id)) return (fit, Outcome.InvalidData, null);

            // Validate the entire log before diagnosing an impossible inventory transition.
            long previous = midnightMinute;
            foreach (var move in movements)
            {
                if (move.Minute < previous || !ValidId(move.BranchId) || !ValidId(move.CrateId) ||
                    (move.Kind != ActionKind.Load && move.Kind != ActionKind.Issue))
                    return (fit, Outcome.InvalidData, null);
                previous = move.Minute;
            }

            var totals = new SortedDictionary<string, (int Loaded, int Issued)>(StringComparer.Ordinal);
            long end = midnightMinute + day;
            foreach (var move in movements)
            {
                if (move.Minute >= end) break;
                bool load = move.Kind == ActionKind.Load;
                bool changed = load ? crates.Add(move.CrateId) : crates.Remove(move.CrateId);
                if (!changed) return (fit, Outcome.Infeasible, null);

                // Each count is bounded by movements.Count.
                totals.TryGetValue(move.BranchId, out var counts);
                if (load) counts.Loaded++;
                else counts.Issued++;
                totals[move.BranchId] = counts;
            }

            return (fit, Outcome.Closed, new Report(crates, totals));
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
