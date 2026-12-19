using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BookRelayCrateDebt
    {
        public enum Kind { Issue = 1, Return = 2 }
        public enum Outcome { CargoBlocked, InvalidData, ExcessReturn, Settled }

        public readonly struct Balance
        {
            public readonly string BranchId;
            public readonly long Crates;

            public Balance(string branchId, long crates)
            {
                BranchId = branchId;
                Crates = crates;
            }
        }

        public readonly struct Movement
        {
            public readonly string Id;
            public readonly string BranchId;
            public readonly Kind Action;
            public readonly long Crates;

            public Movement(string id, string branchId, Kind action, long crates)
            {
                Id = id;
                BranchId = branchId;
                Action = action;
                Crates = crates;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            // Zero-based index in the supplied sequence, null for non-event errors.
            public int? EventIndex { get; }
            public IReadOnlyList<Balance> Closing { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                int? eventIndex = null, IReadOnlyList<Balance> closing = null)
            {
                Verdict = verdict;
                Status = status;
                EventIndex = eventIndex;
                Closing = closing;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Each branch needs an explicit opening balance, including zero.
        public static Result Settle(CargoFit.Feature? declared,
            IReadOnlyList<Balance> opening, IReadOnlyList<Movement> events)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.CargoBlocked);

            if (opening == null || opening.Count == 0 || events == null)
                return new Result(verdict, Outcome.InvalidData);

            var debt = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var b in opening)
            {
                if (!ValidId(b.BranchId) || b.Crates < 0 || debt.ContainsKey(b.BranchId))
                    return new Result(verdict, Outcome.InvalidData);
                debt.Add(b.BranchId, b.Crates);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (!ValidId(e.Id) || !seen.Add(e.Id) || !ValidId(e.BranchId) ||
                    !debt.TryGetValue(e.BranchId, out long current) || e.Crates <= 0 ||
                    (e.Action != Kind.Issue && e.Action != Kind.Return))
                    return new Result(verdict, Outcome.InvalidData, i);

                if (e.Action == Kind.Return)
                {
                    if (e.Crates > current)
                        return new Result(verdict, Outcome.ExcessReturn, i);
                    debt[e.BranchId] = current - e.Crates;
                }
                else
                {
                    if (e.Crates > long.MaxValue - current)
                        return new Result(verdict, Outcome.InvalidData, i);
                    debt[e.BranchId] = current + e.Crates;
                }
            }

            var closing = new List<Balance>(debt.Count);
            foreach (var pair in debt)
                closing.Add(new Balance(pair.Key, pair.Value));
            return new Result(verdict, Outcome.Settled, closing: closing.AsReadOnly());
        }
    }
}
