using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryStopStack
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoSolution, Success }

        public static (Outcome Status, IReadOnlyList<string> Remove, IReadOnlyList<string> Restore)
            Plan(CargoFit.Feature? declared, string branchId,
                IReadOnlyList<(string CrateId, string BranchId)> topFirst)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return Empty(Outcome.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return Empty(Outcome.Incompatible);
            if (string.IsNullOrWhiteSpace(branchId) || topFirst == null || topFirst.Count < 0)
                return Empty(Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int deepest = -1;
            for (int i = 0; i < topFirst.Count; i++)
            {
                var crate = topFirst[i];
                if (string.IsNullOrWhiteSpace(crate.CrateId) ||
                    string.IsNullOrWhiteSpace(crate.BranchId) || !ids.Add(crate.CrateId))
                    return Empty(Outcome.InvalidData);

                if (string.Equals(crate.BranchId, branchId, StringComparison.Ordinal))
                    deepest = i;
            }

            if (deepest < 0) return Empty(Outcome.NoSolution);

            var remove = new List<string>();
            for (int i = 0; i < deepest; i++)
            {
                var crate = topFirst[i];
                if (!string.Equals(crate.BranchId, branchId, StringComparison.Ordinal))
                    remove.Add(crate.CrateId);
            }

            var restore = remove.ToArray();
            Array.Reverse(restore);
            return (Outcome.Success, remove.AsReadOnly(), Array.AsReadOnly(restore));
        }

        private static (Outcome, IReadOnlyList<string>, IReadOnlyList<string>) Empty(Outcome status)
            => (status, Array.Empty<string>(), Array.Empty<string>());
    }
}
