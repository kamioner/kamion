using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class FloorballGoalNets
    {
        public sealed class Result
        {
            public IReadOnlyList<(string GoalId, string NetId)> Pairs { get; }
            public IReadOnlyList<string> MissingGoalIds { get; }

            internal Result(List<(string, string)> pairs, List<string> missing)
            {
                Pairs = pairs.AsReadOnly();
                MissingGoalIds = missing.AsReadOnly();
            }
        }

        // Obie granice szerokości są włączne. Brak siatki jest poprawnym wynikiem.
        public static (CargoFit.Verdict Status, Result Assignment) Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long WidthMm)> goals,
            IReadOnlyList<(string Id, long MinMm, long MaxMm)> nets)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (goals == null) throw new ArgumentNullException(nameof(goals));
            if (nets == null) throw new ArgumentNullException(nameof(nets));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var goal in goals)
                if (string.IsNullOrWhiteSpace(goal.Id) || !ids.Add(goal.Id) || goal.WidthMm <= 0)
                    throw new ArgumentException("Niepoprawne ID lub szerokość bramki.", nameof(goals));

            ids.Clear();
            foreach (var net in nets)
                if (string.IsNullOrWhiteSpace(net.Id) || !ids.Add(net.Id) ||
                    net.MinMm <= 0 || net.MaxMm < net.MinMm)
                    throw new ArgumentException("Niepoprawne ID lub zakres siatki.", nameof(nets));

            var ordered = nets.OrderBy(n => n.MinMm).ToArray();
            var free = new SortedSet<(long MaxMm, string Id)>(
                Comparer<(long MaxMm, string Id)>.Create((a, b) =>
                    a.MaxMm != b.MaxMm ? a.MaxMm.CompareTo(b.MaxMm) : string.CompareOrdinal(a.Id, b.Id)));
            var pairs = new List<(string, string)>();
            var missing = new List<string>();
            int next = 0;
            foreach (var goal in goals.OrderBy(g => g.WidthMm).ThenBy(g => g.Id, StringComparer.Ordinal))
            {
                while (next < ordered.Length && ordered[next].MinMm <= goal.WidthMm)
                {
                    var net = ordered[next++];
                    free.Add((net.MaxMm, net.Id));
                }

                // Za wąska siatka nie przyda się już żadnej kolejnej bramce.
                while (free.Count > 0 && free.Min.MaxMm < goal.WidthMm)
                    free.Remove(free.Min);

                if (free.Count == 0)
                    missing.Add(goal.Id);
                else
                {
                    var best = free.Min;
                    free.Remove(best);
                    pairs.Add((goal.Id, best.Id));
                }
            }
            return (status, new Result(pairs, missing));
        }
    }
}
