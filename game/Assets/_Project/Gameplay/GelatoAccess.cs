using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoAccess
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StoreId;

            public Pallet(string id, string storeId)
            {
                Id = id;
                StoreId = storeId;
            }
        }

        public enum Outcome { NotChecked, InvalidData, Clear, RequiresMove }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public int? StopIndex { get; }
            public string StoreId { get; }
            public IReadOnlyList<IReadOnlyList<string>> BlockersByRow { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int? stop = null,
                string store = null, IReadOnlyList<string>[] blockers = null)
            {
                Fit = fit;
                Status = status;
                StopIndex = stop;
                StoreId = store;
                BlockersByRow = blockers ?? Array.Empty<IReadOnlyList<string>>();
            }
        }

        // Each independent row starts at the door. Stops and rows are zero-based.
        // On RequiresMove, the result preserves row positions, including empty rows.
        public static Result Check(Pallet[][] rows, string[] stores, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, Outcome.NotChecked);

            Result Invalid() => new Result(fit.Status, Outcome.InvalidData);
            if (rows == null || stores == null) return Invalid();

            var stops = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stores.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(stores[i]) || !stops.TryAdd(stores[i], i))
                    return Invalid();
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int first = stores.Length;
            foreach (var row in rows)
            {
                if (row == null) return Invalid();
                int latestAhead = -1;
                foreach (var pallet in row)
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        pallet.StoreId == null || !stops.TryGetValue(pallet.StoreId, out int stop))
                        return Invalid();

                    // Earlier deliveries are gone and equal stops unload together.
                    if (latestAhead > stop) first = Math.Min(first, stop);
                    latestAhead = Math.Max(latestAhead, stop);
                }
            }

            if (first == stores.Length) return new Result(fit.Status, Outcome.Clear);

            var blockers = new IReadOnlyList<string>[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                var idsInRow = new List<string>();
                bool targetBehind = false;
                for (int j = rows[i].Length - 1; j >= 0; j--)
                {
                    var pallet = rows[i][j];
                    int stop = stops[pallet.StoreId];
                    if (stop == first) targetBehind = true;
                    else if (targetBehind && stop > first) idsInRow.Add(pallet.Id);
                }
                idsInRow.Sort(StringComparer.Ordinal);
                blockers[i] = idsInRow.AsReadOnly();
            }
            return new Result(fit.Status, Outcome.RequiresMove, first, stores[first], blockers);
        }
    }
}
