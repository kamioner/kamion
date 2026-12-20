using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialWeights
    {
        public enum Outcome { InvalidData, Infeasible, Selected }

        // Mass ranges include both endpoints.
        public readonly struct Drive
        {
            public readonly string Id;
            public readonly int MinG, MaxG;

            public Drive(string id, int minG, int maxG)
            {
                Id = id;
                MinG = minG;
                MaxG = maxG;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && MinG > 0 && MaxG >= MinG;
            internal bool Accepts(int grams) => grams >= MinG && grams <= MaxG;
        }

        public readonly struct Weight
        {
            public readonly string Id;
            public readonly int MassG;

            public Weight(string id, int massG)
            {
                Id = id;
                MassG = massG;
            }

            internal bool Precedes(Weight other) =>
                other.Id == null || MassG < other.MassG ||
                (MassG == other.MassG && string.CompareOrdinal(Id, other.Id) < 0);
        }

        public readonly struct Pair
        {
            public readonly Weight First, Second;
            public long TotalG => (long)First.MassG + Second.MassG;

            internal Pair(Weight first, Weight second)
            {
                First = first;
                Second = second;
            }
        }

        // Pair positions follow the supplied drives. Ties use (first ID, second ID).
        public static (CargoFit.Verdict Fit, Outcome? Status, Pair? Selection) Select(
            CargoFit.Feature? declared, Drive first, Drive second, IReadOnlyList<Weight> weights)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            if (!first.Valid || !second.Valid || first.Id == second.Id || weights == null)
                return (fit, Outcome.InvalidData, null);

            // Fixing the first weight excludes at most one candidate for the second drive.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Weight lightest = default, reserve = default;
            foreach (var weight in weights)
            {
                if (string.IsNullOrWhiteSpace(weight.Id) || weight.MassG <= 0 || !ids.Add(weight.Id))
                    return (fit, Outcome.InvalidData, null);
                if (!second.Accepts(weight.MassG)) continue;
                if (weight.Precedes(lightest))
                {
                    reserve = lightest;
                    lightest = weight;
                }
                else if (weight.Precedes(reserve)) reserve = weight;
            }

            Pair? best = null;
            foreach (var weight in weights)
            {
                if (!first.Accepts(weight.MassG)) continue;
                var partner = weight.Id == lightest.Id ? reserve : lightest;
                if (partner.Id == null) continue;
                var pair = new Pair(weight, partner);
                if (!best.HasValue || pair.TotalG < best.Value.TotalG ||
                    (pair.TotalG == best.Value.TotalG &&
                     string.CompareOrdinal(weight.Id, best.Value.First.Id) < 0))
                    best = pair;
            }
            return (fit, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }
    }
}
