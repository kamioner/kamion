using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class RailExpoPairs
    {
        public readonly struct Module
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int HeightMm;

            public Module(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public enum Outcome { Blocked, Invalid, Infeasible, Packed }

        // Groups are present only for Packed. An empty manifest needs zero crates.
        public static (CargoFit.Verdict Verdict, Outcome Status, IReadOnlyList<string[]> Groups)
            Pack(CargoFit.Feature? declared, IReadOnlyList<Module> modules, int limitMm, int spacerMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Blocked, null);

            if (modules == null || limitMm <= 0 || spacerMm < 0)
                return (verdict, Outcome.Invalid, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool tooTall = false;
            foreach (var m in modules)
            {
                if (string.IsNullOrWhiteSpace(m.Id) || !ids.Add(m.Id) ||
                    m.WidthMm <= 0 || m.HeightMm <= 0)
                    return (verdict, Outcome.Invalid, null);
                tooTall |= m.HeightMm > limitMm;
            }
            if (tooTall)
                return (verdict, Outcome.Infeasible, null);

            var groups = new List<string[]>();
            foreach (var width in modules.GroupBy(m => m.WidthMm).OrderBy(w => w.Key))
            {
                var levels = width.OrderBy(m => m.Id, StringComparer.Ordinal)
                    .GroupBy(m => m.HeightMm).OrderBy(h => h.Key)
                    .Select(h => new Queue<Module>(h)).ToArray();
                int low = 0, high = levels.Length - 1;
                while (low <= high)
                {
                    var tallest = levels[high].Dequeue();
                    if (levels[high].Count == 0) high--;

                    // If both extremes had partners, those partners also fit together:
                    // neither is taller than the tallest. Swapping preserves the pair count.
                    if (low <= high &&
                        (long)tallest.HeightMm + levels[low].Peek().HeightMm + spacerMm <= limitMm)
                    {
                        groups.Add(new[] { tallest.Id, levels[low].Dequeue().Id });
                        if (levels[low].Count == 0) low++;
                    }
                    else
                        groups.Add(new[] { tallest.Id });
                }
            }
            return (verdict, Outcome.Packed, groups);
        }
    }
}
