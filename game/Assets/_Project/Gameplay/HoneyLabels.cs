using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyLabels
    {
        public readonly struct Label
        {
            public readonly string Variety;
            public readonly int HarvestYear, Grams;

            public Label(string variety, int harvestYear, int grams)
            {
                Variety = variety;
                HarvestYear = harvestYear;
                Grams = grams;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Variety) &&
                HarvestYear >= DateTime.MinValue.Year && HarvestYear <= DateTime.MaxValue.Year && Grams > 0;
        }

        public readonly struct Roll
        {
            public readonly string Id;
            public readonly Label Label;
            public readonly int Remaining, Capacity;

            public Roll(string id, Label label, int remaining, int capacity)
            {
                Id = id;
                Label = label;
                Remaining = remaining;
                Capacity = capacity;
            }
        }

        public readonly struct Draw
        {
            public readonly string RollId;
            public readonly int Count;

            internal Draw(string rollId, int count)
            {
                RollId = rollId;
                Count = count;
            }
        }

        public enum Status { Unknown, Incompatible, InvalidData, Complete, Shortage }

        public readonly struct Result
        {
            public readonly Status Status;
            public readonly IReadOnlyList<Draw> Draws;
            public readonly int? Shortfall;

            internal Result(Status status, IReadOnlyList<Draw> draws = null, int? shortfall = null)
            {
                Status = status;
                Draws = draws ?? Array.Empty<Draw>();
                Shortfall = shortfall;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, Label batch, int jars, IReadOnlyList<Roll> rolls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit == CargoFit.Verdict.Incompatible ? Status.Incompatible : Status.Unknown);

            if (!batch.Valid || jars < 0 || rolls == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<Roll>();
            foreach (var roll in rolls)
            {
                if (string.IsNullOrWhiteSpace(roll.Id) || !ids.Add(roll.Id) || !roll.Label.Valid ||
                    roll.Capacity <= 0 || roll.Remaining < 0 || roll.Remaining > roll.Capacity)
                    return new Result(Status.InvalidData);

                if (roll.Remaining > 0 && roll.Label.Variety == batch.Variety &&
                    roll.Label.HarvestYear == batch.HarvestYear && roll.Label.Grams == batch.Grams)
                    candidates.Add(roll);
            }

            candidates.Sort(CompareRolls);
            var draws = new List<Draw>();
            // Odejmujemy od zapotrzebowania, więc łączny zapas może przekraczać int.MaxValue.
            int missing = jars;
            foreach (var roll in candidates)
            {
                if (missing == 0) break;
                int count = Math.Min(roll.Remaining, missing);
                draws.Add(new Draw(roll.Id, count));
                missing -= count;
            }
            return new Result(missing == 0 ? Status.Complete : Status.Shortage, draws.AsReadOnly(), missing);
        }

        private static int CompareRolls(Roll a, Roll b)
        {
            bool fullA = a.Remaining == a.Capacity;
            bool fullB = b.Remaining == b.Capacity;
            if (fullA != fullB) return fullA ? 1 : -1;
            if (!fullA && a.Remaining != b.Remaining) return a.Remaining.CompareTo(b.Remaining);
            return string.CompareOrdinal(a.Id, b.Id);
        }
    }
}
