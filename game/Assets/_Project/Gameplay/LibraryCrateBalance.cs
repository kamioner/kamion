using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryCrateBalance
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoSolution, Success }
        public enum Movement { Issue, Return }

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly string BranchId;
            public readonly Movement Kind;
            public readonly long Units;

            public Entry(string id, string branchId, Movement kind, long units)
            {
                Id = id;
                BranchId = branchId;
                Kind = kind;
                Units = units;
            }
        }

        // Positive balances are crates still owed. NoSolution retains the signed
        // closing balances and the first excess, even if later issues cover it.
        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly IReadOnlyDictionary<string, long> Balances;
            public readonly Entry? FirstOverReturn;
            public readonly long Excess;

            internal Result(Outcome status, SortedDictionary<string, long> balances = null,
                Entry? first = null, long excess = 0)
            {
                Status = status;
                Balances = balances ?? new SortedDictionary<string, long>(StringComparer.Ordinal);
                FirstOverReturn = first;
                Excess = excess;
            }
        }

        public static Result Calculate(CargoFit.Feature? declared,
            IReadOnlyList<(string BranchId, long Units)> opening, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Outcome.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Outcome.Incompatible);
            if (opening == null || entries == null) return new Result(Outcome.InvalidData);

            var balances = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var branch in opening)
            {
                if (string.IsNullOrWhiteSpace(branch.BranchId) || branch.Units < 0 ||
                    balances.ContainsKey(branch.BranchId))
                    return new Result(Outcome.InvalidData);
                balances.Add(branch.BranchId, branch.Units);
            }

            var seen = new Dictionary<string, Entry>(StringComparer.Ordinal);
            Entry? first = null;
            long excess = 0;
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.BranchId) ||
                    entry.Units < 0 || (entry.Kind != Movement.Issue && entry.Kind != Movement.Return) ||
                    !balances.TryGetValue(entry.BranchId, out long balance))
                    return new Result(Outcome.InvalidData);

                if (seen.TryGetValue(entry.Id, out var previous))
                {
                    if (previous.BranchId != entry.BranchId || previous.Kind != entry.Kind ||
                        previous.Units != entry.Units)
                        return new Result(Outcome.InvalidData);
                    continue;
                }
                seen.Add(entry.Id, entry);

                try
                {
                    balance = entry.Kind == Movement.Issue
                        ? checked(balance + entry.Units)
                        : checked(balance - entry.Units);
                }
                catch (OverflowException)
                {
                    return new Result(Outcome.InvalidData);
                }
                balances[entry.BranchId] = balance;
                if (balance < 0 && !first.HasValue)
                {
                    first = entry;
                    excess = -balance; // First crossing starts from a nonnegative balance.
                }
            }
            return new Result(first.HasValue ? Outcome.NoSolution : Outcome.Success, balances, first, excess);
        }
    }
}
