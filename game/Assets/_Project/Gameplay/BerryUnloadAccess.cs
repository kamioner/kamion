using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryUnloadAccess
    {
        public enum Outcome { InvalidData, Feasible, Blocked }

        public sealed class Result
        {
            public Outcome Status { get; }
            // One-based, absent unless blocked.
            public int? BlockedStep { get; }
            public string BlockedPallet { get; }
            public IReadOnlyList<string> Obstacles { get; }

            internal Result(Outcome status, int? step = null, string pallet = null,
                string[] obstacles = null)
            {
                Status = status;
                BlockedStep = step;
                BlockedPallet = pallet;
                Obstacles = Array.AsReadOnly(obstacles ?? Array.Empty<string>());
            }
        }

        // Each row starts at the door. An empty load accepts only an empty plan.
        public static (CargoFit.Verdict Fit, Result Operation) Check(
            CargoFit.Feature? declared, string[][] rows, string[] plan)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            var positions = new Dictionary<string, (int Row, int Depth)>(StringComparer.Ordinal);
            if (!TryIndex(rows, plan, positions))
                return (fit.Status, new Result(Outcome.InvalidData));

            var fronts = new int[rows.Length];
            for (int i = 0; i < plan.Length; i++)
            {
                var (row, depth) = positions[plan[i]];
                int front = fronts[row];
                if (depth != front)
                {
                    // A validated permutation cannot request an already removed pallet.
                    var obstacles = new string[depth - front];
                    Array.Copy(rows[row], front, obstacles, 0, obstacles.Length);
                    return (fit.Status, new Result(Outcome.Blocked, i + 1, plan[i], obstacles));
                }
                fronts[row]++;
            }
            return (fit.Status, new Result(Outcome.Feasible));
        }

        private static bool TryIndex(string[][] rows, string[] plan,
            Dictionary<string, (int Row, int Depth)> positions)
        {
            if (rows == null || plan == null) return false;
            for (int r = 0; r < rows.Length; r++)
            {
                var row = rows[r];
                // Bound the total by the plan length without summing row lengths.
                if (row == null || row.Length > plan.Length - positions.Count) return false;
                for (int d = 0; d < row.Length; d++)
                {
                    string id = row[d];
                    if (string.IsNullOrWhiteSpace(id) || id.Trim() != id ||
                        !positions.TryAdd(id, (r, d))) return false;
                }
            }

            if (positions.Count != plan.Length) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in plan)
                if (id == null || !positions.ContainsKey(id) || !seen.Add(id)) return false;
            return true;
        }
    }
}
