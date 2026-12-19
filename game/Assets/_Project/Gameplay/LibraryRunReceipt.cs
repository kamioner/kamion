using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunReceipt
    {
        public enum Outcome { NotEvaluated, NoSolution, Success }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string BranchId;
            public readonly long RateGrosze;

            public Crate(string id, string branchId, long rateGrosze)
            {
                Id = id;
                BranchId = branchId;
                RateGrosze = rateGrosze;
            }
        }

        public sealed class BranchTotal
        {
            public string BranchId { get; }
            public long Grosze { get; }
            public IReadOnlyList<string> CrateIds { get; }

            internal BranchTotal(string branchId, long grosze, List<string> crateIds)
            {
                BranchId = branchId;
                Grosze = grosze;
                CrateIds = crateIds.AsReadOnly();
            }
        }

        public sealed class Settlement
        {
            public IReadOnlyList<BranchTotal> Branches { get; }
            public long TotalGrosze { get; }
            public IReadOnlyList<string> Confirmed { get; }
            public IReadOnlyList<string> Unsettled { get; }
            public IReadOnlyList<string> Foreign { get; }
            public int Duplicates { get; }

            internal Settlement(List<BranchTotal> branches, long totalGrosze,
                List<string> confirmed, List<string> unsettled, List<string> foreign, int duplicates)
            {
                Branches = branches.AsReadOnly();
                TotalGrosze = totalGrosze;
                Confirmed = confirmed.AsReadOnly();
                Unsettled = unsettled.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Duplicates = duplicates;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Confirmations are events: first valid crate ID posts the manifest rate.
        // Repeats are ignored. Unknown crate IDs are rejected without posting.
        // Unsettled crates stay off the books. Empty manifest is NoSolution.
        // Invalid IDs, duplicate manifest IDs, negative rates and overflow throw.
        public static (CargoFit.Verdict Status, Outcome Result, Settlement Receipt) Settle(
            CargoFit.Feature? declared, IReadOnlyList<Crate> manifest,
            IReadOnlyList<string> confirmations)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Outcome.NotEvaluated, null);

            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (confirmations == null) throw new ArgumentNullException(nameof(confirmations));

            var crates = new Dictionary<string, Crate>(StringComparer.Ordinal);
            foreach (Crate crate in manifest)
            {
                if (!ValidId(crate.Id) || !ValidId(crate.BranchId))
                    throw new ArgumentException("Crate and branch IDs must be nonempty and trimmed.", nameof(manifest));
                if (crate.RateGrosze < 0)
                    throw new ArgumentOutOfRangeException(nameof(manifest), crate.RateGrosze, "Rate must be nonnegative.");
                if (!crates.TryAdd(crate.Id, crate))
                    throw new ArgumentException("Duplicate crate ID.", nameof(manifest));
            }

            foreach (string id in confirmations)
            {
                if (!ValidId(id))
                    throw new ArgumentException("Confirmation ID must be nonempty and trimmed.", nameof(confirmations));
            }

            if (crates.Count == 0)
                return (status, Outcome.NoSolution, null);

            var posted = new HashSet<string>(StringComparer.Ordinal);
            var confirmed = new List<string>();
            var foreign = new List<string>();
            var foreignSeen = new HashSet<string>(StringComparer.Ordinal);
            int duplicates = 0;
            var branchGrosze = new Dictionary<string, long>(StringComparer.Ordinal);
            var branchCrates = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            long total = 0;

            foreach (string id in confirmations)
            {
                if (!crates.TryGetValue(id, out Crate crate))
                {
                    if (!foreignSeen.Add(id))
                        duplicates = checked(duplicates + 1);
                    else
                        foreign.Add(id);
                    continue;
                }

                if (!posted.Add(id))
                {
                    duplicates = checked(duplicates + 1);
                    continue;
                }

                confirmed.Add(id);
                total = checked(total + crate.RateGrosze);
                if (!branchGrosze.TryGetValue(crate.BranchId, out long current))
                {
                    branchGrosze.Add(crate.BranchId, crate.RateGrosze);
                    branchCrates.Add(crate.BranchId, new List<string> { id });
                }
                else
                {
                    branchGrosze[crate.BranchId] = checked(current + crate.RateGrosze);
                    branchCrates[crate.BranchId].Add(id);
                }
            }

            var unsettled = new List<string>();
            foreach (string id in crates.Keys)
                if (!posted.Contains(id)) unsettled.Add(id);
            unsettled.Sort(StringComparer.Ordinal);

            var branchIds = new List<string>(branchGrosze.Keys);
            branchIds.Sort(StringComparer.Ordinal);
            var branches = new List<BranchTotal>(branchIds.Count);
            foreach (string branchId in branchIds)
                branches.Add(new BranchTotal(branchId, branchGrosze[branchId], branchCrates[branchId]));

            return (status, Outcome.Success, new Settlement(
                branches, total, confirmed, unsettled, foreign, duplicates));
        }
    }
}
