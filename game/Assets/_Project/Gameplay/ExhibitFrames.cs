using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class ExhibitFrames
    {
        public enum Operation { Issue, Return }
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Entry
        {
            public readonly string PointId;
            public readonly string TypeId;
            public readonly Operation Action;
            public readonly long Count;

            public Entry(string pointId, string typeId, Operation action, long count)
            {
                PointId = pointId;
                TypeId = typeId;
                Action = action;
                Count = count;
            }
        }

        private static readonly IReadOnlyDictionary<(string, string), long> Empty =
            new ReadOnlyDictionary<(string, string), long>(new Dictionary<(string, string), long>());

        // ExcessReturnIndex is zero-based. NoSolution preserves the balances before that entry.
        public static (Outcome Status, IReadOnlyDictionary<(string PointId, string TypeId), long> Balances,
            int? ExcessReturnIndex) Settle(CargoFit.Feature? declared, IReadOnlyList<Entry> entries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, Empty, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, Empty, null);
            if (entries == null)
                return (Outcome.InvalidInput, Empty, null);

            // Tuple equality compares both strings ordinally.
            var balances = new Dictionary<(string, string), long>();
            var result = new ReadOnlyDictionary<(string, string), long>(balances);
            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                if (string.IsNullOrWhiteSpace(entry.PointId) || string.IsNullOrWhiteSpace(entry.TypeId) ||
                    entry.Count < 0 || (entry.Action != Operation.Issue && entry.Action != Operation.Return))
                    return (Outcome.InvalidInput, Empty, null);

                var key = (entry.PointId, entry.TypeId);
                balances.TryGetValue(key, out long balance);
                if (entry.Action == Operation.Return)
                {
                    if (entry.Count > balance)
                        return (Outcome.NoSolution, result, i);
                    balances[key] = balance - entry.Count;
                }
                else
                {
                    if (entry.Count > long.MaxValue - balance)
                        return (Outcome.InvalidInput, Empty, null);
                    balances[key] = balance + entry.Count;
                }
            }
            return (Outcome.Success, result, null);
        }
    }
}
