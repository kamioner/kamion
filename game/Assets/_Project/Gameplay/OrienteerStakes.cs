using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class OrienteerStakes
    {
        public readonly struct Point
        {
            public readonly string Id;
            public readonly int MinimumMm;

            public Point(string id, int minimumMm) => (Id, MinimumMm) = (id, minimumMm);
        }

        public readonly struct Stake
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly bool Damaged;

            public Stake(string id, int lengthMm, bool damaged) =>
                (Id, LengthMm, Damaged) = (id, lengthMm, damaged);
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string PointId, string StakeId)> Pairs { get; }
            public IReadOnlyList<string> Unassigned { get; }
            public bool Complete => Unassigned.Count == 0;

            internal Plan(List<(string, string)> pairs, List<string> unassigned)
            {
                Pairs = pairs.AsReadOnly();
                Unassigned = unassigned.AsReadOnly();
            }
        }

        // A blocked declaration has no plan. Invalid definitions throw even for damaged stock.
        public static (CargoFit.Verdict Status, Plan Result) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Point> points, IReadOnlyList<Stake> stakes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (points == null) throw new ArgumentNullException(nameof(points));
            if (stakes == null) throw new ArgumentNullException(nameof(stakes));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var point in points)
                Validate(ids, point.Id, point.MinimumMm, nameof(points));
            ids.Clear();
            foreach (var stake in stakes)
                Validate(ids, stake.Id, stake.LengthMm, nameof(stakes));

            var stock = stakes.Where(s => !s.Damaged)
                .OrderByDescending(s => s.LengthMm)
                .ThenByDescending(s => s.Id, StringComparer.Ordinal).ToArray();
            var free = new Stack<string>();
            var pairs = new List<(string, string)>();
            var unassigned = new List<string>();
            int next = 0;
            foreach (var point in points.OrderByDescending(p => p.MinimumMm)
                         .ThenBy(p => p.Id, StringComparer.Ordinal))
            {
                // Minima only decrease. The last eligible stake pushed is shortest,
                // with the smallest ordinal ID among ties.
                while (next < stock.Length && stock[next].LengthMm >= point.MinimumMm)
                    free.Push(stock[next++].Id);

                if (free.Count == 0) unassigned.Add(point.Id);
                else pairs.Add((point.Id, free.Pop()));
            }
            return (fit.Status, new Plan(pairs, unassigned));
        }

        static void Validate(HashSet<string> ids, string id, int mm, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                throw new ArgumentException("Expected a unique, nonblank, trimmed ID.", parameter);
            if (mm <= 0)
                throw new ArgumentOutOfRangeException(parameter, mm, "Length must be positive.");
        }
    }
}
