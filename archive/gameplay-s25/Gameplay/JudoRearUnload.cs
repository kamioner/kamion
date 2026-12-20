using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoRearUnload
    {
        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Success }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string HallId;

            public Pallet(string id, string hallId)
            {
                Id = id;
                HallId = hallId;
            }
        }

        public sealed class Stop
        {
            public string HallId { get; }
            public IReadOnlyList<string> Temporary { get; }
            public IReadOnlyList<string> Delivered { get; }

            internal Stop(string hallId, List<string> temporary, List<string> delivered)
            {
                HallId = hallId;
                Temporary = temporary.AsReadOnly();
                Delivered = delivered.AsReadOnly();
            }
        }

        // Each row starts at the doors. The first visit serves all pallets for that hall.
        public static (CargoFit.Verdict Verdict, Outcome Status, IReadOnlyList<Stop> Stops) Plan(
            CargoFit.Feature? declared, (string Id, Pallet[] FromDoors)[] rows, string[] route)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.NotEvaluated, null);
            if (rows == null || route == null)
                return (verdict, Outcome.InvalidData, null);

            var halls = new HashSet<string>(StringComparer.Ordinal);
            foreach (string hall in route)
            {
                if (string.IsNullOrWhiteSpace(hall)) return (verdict, Outcome.InvalidData, null);
                halls.Add(hall);
            }

            var cargo = new SortedDictionary<string, List<Pallet>>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool unreachable = false;
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || cargo.ContainsKey(row.Id) || row.FromDoors == null)
                    return (verdict, Outcome.InvalidData, null);

                foreach (var pallet in row.FromDoors)
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        string.IsNullOrWhiteSpace(pallet.HallId))
                        return (verdict, Outcome.InvalidData, null);
                    if (!halls.Contains(pallet.HallId)) unreachable = true;
                }
                cargo.Add(row.Id, new List<Pallet>(row.FromDoors));
            }
            if (unreachable) return (verdict, Outcome.Infeasible, null);

            var stops = new List<Stop>(route.Length);
            foreach (string hall in route)
            {
                var temporary = new List<string>();
                var delivered = new List<string>();
                foreach (var row in cargo.Values)
                {
                    // One prefix per row prevents double counting shared blockers.
                    int last = row.FindLastIndex(p => p.HallId == hall);
                    if (last < 0) continue;
                    for (int i = 0; i <= last; i++)
                    {
                        var pallet = row[i];
                        (pallet.HallId == hall ? delivered : temporary).Add(pallet.Id);
                    }
                    // Stable removal leaves blockers in their restored positions.
                    row.RemoveAll(p => p.HallId == hall);
                }
                stops.Add(new Stop(hall, temporary, delivered));
            }
            return (verdict, Outcome.Success, stops.AsReadOnly());
        }
    }
}
