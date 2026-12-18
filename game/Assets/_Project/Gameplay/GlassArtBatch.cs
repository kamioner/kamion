using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtBatch
    {
        public readonly struct Demand
        {
            public readonly string ColorId;
            public readonly long Units;

            public Demand(string colorId, long units)
            {
                ColorId = colorId;
                Units = units;
            }
        }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly string ColorId;
            public readonly long Units;

            public Batch(string id, string colorId, long units)
            {
                Id = id;
                ColorId = colorId;
                Units = units;
            }
        }

        public readonly struct Choice
        {
            public readonly string ColorId;
            public readonly string SelectedBatchId;
            public readonly long Surplus;
            public readonly long Shortage;

            internal Choice(Demand demand, Batch best)
            {
                ColorId = demand.ColorId;
                // A missing batch has zero units. Never approve a partial batch.
                bool covered = best.Units >= demand.Units;
                SelectedBatchId = covered ? best.Id : null;
                Surplus = covered ? best.Units - demand.Units : 0;
                Shortage = covered ? 0 : demand.Units - best.Units;
            }
        }

        // Demands define the window's colors. Results follow demand order.
        public static (CargoFit.Verdict Verdict, bool InvalidData, IReadOnlyList<Choice> Choices)
            Select(CargoFit.Feature? declared, IReadOnlyList<Demand> demands, IReadOnlyList<Batch> batches)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, false, null);
            if (demands == null || demands.Count == 0 || batches == null)
                return (verdict, true, null);

            var index = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < demands.Count; i++)
            {
                var demand = demands[i];
                if (string.IsNullOrWhiteSpace(demand.ColorId) || demand.Units <= 0 ||
                    !index.TryAdd(demand.ColorId, i))
                    return (verdict, true, null);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Batch[demands.Count];
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    string.IsNullOrWhiteSpace(batch.ColorId) || batch.Units <= 0 ||
                    !index.TryGetValue(batch.ColorId, out int i))
                    return (verdict, true, null);

                if (Better(batch, best[i], demands[i].Units))
                    best[i] = batch;
            }

            var choices = new Choice[demands.Count];
            for (int i = 0; i < choices.Length; i++)
                choices[i] = new Choice(demands[i], best[i]);
            return (verdict, false, Array.AsReadOnly(choices));
        }

        private static bool Better(Batch candidate, Batch current, long required)
        {
            if (candidate.Units == current.Units)
                return string.CompareOrdinal(candidate.Id, current.Id) < 0;
            if (current.Units < required)
                return candidate.Units > current.Units;
            return candidate.Units >= required && candidate.Units < current.Units;
        }
    }
}
