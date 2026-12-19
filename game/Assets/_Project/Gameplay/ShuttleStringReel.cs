using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleStringReel
    {
        public sealed class Result
        {
            public IReadOnlyList<(string RepairId, string ReelId)> Cuts { get; }
            public IReadOnlyList<(string Id, string TypeId, long LengthMm)> Remaining { get; }
            public IReadOnlyList<string> Skipped { get; }

            internal Result(List<(string, string)> cuts, List<(string, string, long)> remaining,
                List<string> skipped)
            {
                Cuts = cuts.AsReadOnly();
                Remaining = remaining.AsReadOnly();
                Skipped = skipped.AsReadOnly();
            }
        }

        // Empty reels are valid stock. A missing string type skips the repair.
        public static (CargoFit.Verdict Status, Result Plan) Cut(CargoFit.Feature? declared,
            IReadOnlyList<(string Id, string TypeId, long LengthMm)> reels,
            IReadOnlyList<(string Id, string TypeId, long LengthMm)> repairs)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            Validate(reels, nameof(reels), 0);
            Validate(repairs, nameof(repairs), 1);
            var stock = new List<(string Id, string TypeId, long LengthMm)>(reels);
            stock.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var cuts = new List<(string, string)>();
            var skipped = new List<string>();

            foreach (var repair in repairs)
            {
                int best = -1;
                // Stock stays in ordinal ID order, so the first equal length wins.
                for (int i = 0; i < stock.Count; i++)
                {
                    var reel = stock[i];
                    if (reel.TypeId != repair.TypeId || reel.LengthMm < repair.LengthMm) continue;
                    if (best < 0 || reel.LengthMm < stock[best].LengthMm) best = i;
                }

                if (best < 0)
                {
                    skipped.Add(repair.Id);
                    continue;
                }

                var chosen = stock[best];
                chosen.LengthMm = checked(chosen.LengthMm - repair.LengthMm);
                stock[best] = chosen;
                cuts.Add((repair.Id, chosen.Id));
            }
            return (status, new Result(cuts, stock, skipped));
        }

        private static void Validate(IReadOnlyList<(string Id, string TypeId, long LengthMm)> rows,
            string parameter, long minimumMm)
        {
            if (rows == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id))
                    throw new ArgumentException("Expected a nonblank unique ID.", parameter);
                if (string.IsNullOrWhiteSpace(row.TypeId))
                    throw new ArgumentException("Missing string type ID.", parameter);
                if (row.LengthMm < minimumMm)
                    throw new ArgumentOutOfRangeException(parameter, row.LengthMm, "Invalid length in mm.");
            }
        }
    }
}
