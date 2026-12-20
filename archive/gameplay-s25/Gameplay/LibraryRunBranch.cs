using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunBranch
    {
        public enum Outcome
        {
            Blocked,
            InvalidData,
            Infeasible,
            Packed
        }

        public enum RefusalReason
        {
            None,
            TareExceedsLimit,
            CrateExceedsLimit
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string BranchId;
            public readonly long MassGrams;

            public Crate(string id, string branchId, long massGrams)
            {
                Id = id;
                BranchId = branchId;
                MassGrams = massGrams;
            }
        }

        public readonly struct Pallet
        {
            public readonly string BranchId;
            public readonly int IndexInBranch;
            public readonly IReadOnlyList<string> CrateIds;
            public readonly long NetGrams;
            public readonly long TareGrams;
            public readonly long GrossGrams;

            internal Pallet(string branchId, int indexInBranch, IReadOnlyList<string> crateIds,
                long netGrams, long tareGrams, long grossGrams)
            {
                BranchId = branchId;
                IndexInBranch = indexInBranch;
                CrateIds = crateIds;
                NetGrams = netGrams;
                TareGrams = tareGrams;
                GrossGrams = grossGrams;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly RefusalReason Reason;
            public readonly IReadOnlyList<Pallet> Pallets;
            public readonly string FailedBranchId;
            public readonly string FailedCrateId;

            internal Result(CargoFit.Verdict verdict, Outcome status,
                RefusalReason reason = RefusalReason.None,
                IReadOnlyList<Pallet> pallets = null,
                string failedBranchId = null,
                string failedCrateId = null)
            {
                Verdict = verdict;
                Status = status;
                Reason = reason;
                Pallets = pallets;
                FailedBranchId = failedBranchId;
                FailedCrateId = failedCrateId;
            }
        }

        // Groups full crates by branch (branches sorted Ordinal, crates kept in manifest order)
        // and splits each branch into pallets limited by crate count and gross mass including tare.
        public static Result Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<string> branchIds,
            IReadOnlyList<Crate> crates,
            int maxCratesPerPallet,
            long maxGrossGrams,
            long tareGrams)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, Outcome.Blocked);

            if (branchIds == null || crates == null ||
                maxCratesPerPallet <= 0 || maxGrossGrams <= 0 || tareGrams < 0)
                return new Result(fit.Status, Outcome.InvalidData);

            var knownBranches = new HashSet<string>(StringComparer.Ordinal);
            foreach (string branchId in branchIds)
            {
                if (!IsValidId(branchId) || !knownBranches.Add(branchId))
                    return new Result(fit.Status, Outcome.InvalidData);
            }

            var seenCrates = new HashSet<string>(StringComparer.Ordinal);
            var byBranch = new SortedDictionary<string, List<Crate>>(StringComparer.Ordinal);
            foreach (var crate in crates)
            {
                if (!IsValidId(crate.Id) || !seenCrates.Add(crate.Id) ||
                    !IsValidId(crate.BranchId) || !knownBranches.Contains(crate.BranchId) ||
                    crate.MassGrams <= 0)
                    return new Result(fit.Status, Outcome.InvalidData);

                if (!byBranch.TryGetValue(crate.BranchId, out var list))
                {
                    list = new List<Crate>();
                    byBranch.Add(crate.BranchId, list);
                }
                list.Add(crate);
            }

            if (crates.Count == 0)
                return new Result(fit.Status, Outcome.Packed, RefusalReason.None, Array.Empty<Pallet>());

            // Tare alone exceeds the pallet gross mass limit.
            if (tareGrams > maxGrossGrams)
                return new Result(fit.Status, Outcome.Infeasible, RefusalReason.TareExceedsLimit);

            long payloadLimit = maxGrossGrams - tareGrams;

            // Validate crate feasibility in manifest order before building any pallets.
            foreach (var crate in crates)
            {
                if (crate.MassGrams > payloadLimit)
                    return new Result(fit.Status, Outcome.Infeasible, RefusalReason.CrateExceedsLimit,
                        null, crate.BranchId, crate.Id);
            }

            var pallets = new List<Pallet>();
            foreach (var pair in byBranch)
            {
                string branchId = pair.Key;
                var branchCrates = pair.Value;
                int indexInBranch = 1;
                var currentIds = new List<string>();
                long currentNet = 0;

                foreach (var crate in branchCrates)
                {
                    if (currentIds.Count > 0 &&
                        (currentIds.Count >= maxCratesPerPallet ||
                         crate.MassGrams > payloadLimit - currentNet))
                    {
                        pallets.Add(new Pallet(
                            branchId,
                            indexInBranch++,
                            currentIds.AsReadOnly(),
                            currentNet,
                            tareGrams,
                            tareGrams + currentNet));
                        currentIds = new List<string>();
                        currentNet = 0;
                    }

                    currentIds.Add(crate.Id);
                    currentNet += crate.MassGrams;
                }

                if (currentIds.Count > 0)
                {
                    pallets.Add(new Pallet(
                        branchId,
                        indexInBranch,
                        currentIds.AsReadOnly(),
                        currentNet,
                        tareGrams,
                        tareGrams + currentNet));
                }
            }

            return new Result(fit.Status, Outcome.Packed, RefusalReason.None, pallets.AsReadOnly());
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
