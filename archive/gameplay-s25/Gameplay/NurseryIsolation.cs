using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryIsolation
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoMatch, Found }

        // A null slot separates pallets. Conflicts use zero-based indices in row order.
        public static (Outcome Status, IReadOnlyList<(int Left, int Right)> Conflicts) Find(
            CargoFit.Feature? declared, IReadOnlyList<string> slots,
            IReadOnlyList<(string First, string Second)> forbidden)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var empty = Array.Empty<(int, int)>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, empty);
            if (slots == null || forbidden == null) return (Outcome.InvalidInput, empty);

            var rules = new HashSet<(string, string)>();
            foreach (var pair in forbidden)
            {
                if (string.IsNullOrWhiteSpace(pair.First) || string.IsNullOrWhiteSpace(pair.Second))
                    return (Outcome.InvalidInput, empty);
                rules.Add((pair.First, pair.Second));
                rules.Add((pair.Second, pair.First));
            }

            var conflicts = new List<(int, int)>();
            string previous = null;
            // Count is an int. The last index is at most int.MaxValue - 1.
            for (int i = 0; i < slots.Count; i++)
            {
                string current = slots[i];
                if (current != null && string.IsNullOrWhiteSpace(current))
                    return (Outcome.InvalidInput, empty);
                if (previous != null && current != null && rules.Contains((previous, current)))
                    conflicts.Add((i - 1, i));
                previous = current;
            }

            return (conflicts.Count == 0 ? Outcome.NoMatch : Outcome.Found, conflicts);
        }
    }
}
