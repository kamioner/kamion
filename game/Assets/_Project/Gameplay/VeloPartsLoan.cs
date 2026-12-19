using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class VeloPartsLoan
    {
        public enum Status { BlockedByCargo, InvalidData, Infeasible, Success }
        public enum ActionKind { Issue, Return }

        public readonly struct LoanEvent
        {
            public readonly ActionKind Kind;
            public readonly string KitId, BranchId;
            public readonly long Minute;
            public readonly long? DueMinute;

            public LoanEvent(ActionKind kind, string kitId, string branchId, long minute, long? dueMinute = null)
            {
                Kind = kind;
                KitId = kitId;
                BranchId = branchId;
                Minute = minute;
                DueMinute = dueMinute;
            }
        }

        public readonly struct OpenLoan
        {
            public readonly string KitId, BranchId;
            public readonly long OverdueMinutes;

            internal OpenLoan(LoanEvent issue, long inspection)
            {
                KitId = issue.KitId;
                BranchId = issue.BranchId;
                // Both times are nonnegative, so even the largest difference fits in long.
                OverdueMinutes = Math.Max(0L, inspection - issue.DueMinute.Value);
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static HashSet<string> Catalog(IReadOnlyList<string> ids)
        {
            if (ids == null) return null;
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (!ValidId(id) || !known.Add(id)) return null;
            return known;
        }

        // Times are absolute simulation minutes. Equal timestamps retain input order.
        public static (CargoFit.Verdict Cargo, Status State, IReadOnlyList<OpenLoan> Loans) Inspect(
            CargoFit.Feature? declared, IReadOnlyList<string> kits, IReadOnlyList<string> branches,
            IReadOnlyList<LoanEvent> history, long inspection)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Status.BlockedByCargo, null);

            var knownKits = Catalog(kits);
            var knownBranches = Catalog(branches);
            if (knownKits == null || knownBranches == null || history == null || inspection < 0)
                return (cargo, Status.InvalidData, null);

            var active = new SortedDictionary<string, LoanEvent>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var e in history)
            {
                if (e.Minute > inspection) continue;
                if (e.Minute < previous || !knownKits.Contains(e.KitId) || !knownBranches.Contains(e.BranchId))
                    return (cargo, Status.InvalidData, null);
                previous = e.Minute;

                switch (e.Kind)
                {
                    case ActionKind.Issue:
                        if (!e.DueMinute.HasValue || e.DueMinute.Value < e.Minute)
                            return (cargo, Status.InvalidData, null);
                        if (active.ContainsKey(e.KitId))
                            return (cargo, Status.Infeasible, null);
                        active.Add(e.KitId, e);
                        break;
                    case ActionKind.Return:
                        if (e.DueMinute.HasValue)
                            return (cargo, Status.InvalidData, null);
                        if (!active.TryGetValue(e.KitId, out var issue) || issue.BranchId != e.BranchId)
                            return (cargo, Status.Infeasible, null);
                        active.Remove(e.KitId);
                        break;
                    default:
                        return (cargo, Status.InvalidData, null);
                }
            }

            var loans = new List<OpenLoan>(active.Count);
            foreach (var issue in active.Values)
                loans.Add(new OpenLoan(issue, inspection));
            return (cargo, Status.Success, loans.AsReadOnly());
        }
    }
}
