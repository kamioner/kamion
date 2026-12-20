using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SquashRearUnload
    {
        public enum Outcome { FitRejected, InvalidData, Infeasible, Success }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string Club;
            public Pallet(string id, string club) => (Id, Club) = (id, club);
        }

        public readonly struct Row
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> FromDoor;
            public Row(string id, IReadOnlyList<Pallet> fromDoor) => (Id, FromDoor) = (id, fromDoor);
        }

        public sealed class Stop
        {
            public string Club { get; }
            public IReadOnlyList<string> Temporary { get; }
            public IReadOnlyList<string> Delivered { get; }

            internal Stop(string club, List<string> temporary, List<string> delivered)
            {
                Club = club;
                Temporary = temporary.AsReadOnly();
                Delivered = delivered.AsReadOnly();
            }
        }

        // All cargo for a club leaves at its first visit. Staging space is reused between rows.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Stop> Stops) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Row> rows, IReadOnlyList<string> clubs,
            int? stagingSlots = null)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Outcome.FitRejected, null);
            if (rows == null || clubs == null || stagingSlots < 0)
                return (fit, Outcome.InvalidData, null);

            var route = new HashSet<string>(StringComparer.Ordinal);
            foreach (string club in clubs)
            {
                if (string.IsNullOrWhiteSpace(club)) return (fit, Outcome.InvalidData, null);
                route.Add(club);
            }

            var cargo = new SortedDictionary<string, List<Pallet>>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long count = 0;
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.Id) || cargo.ContainsKey(row.Id) ||
                    row.FromDoor == null || (count += row.FromDoor.Count) > int.MaxValue)
                    return (fit, Outcome.InvalidData, null);

                var copy = new List<Pallet>();
                foreach (var pallet in row.FromDoor)
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                        !route.Contains(pallet.Club))
                        return (fit, Outcome.InvalidData, null);
                    copy.Add(pallet);
                }
                cargo.Add(row.Id, copy);
            }

            var stops = new List<Stop>();
            foreach (string club in clubs)
            {
                var temporary = new List<string>();
                var delivered = new List<string>();
                foreach (var row in cargo.Values)
                {
                    int last = row.FindLastIndex(p => p.Club == club);
                    if (last < 0) continue;

                    // Compact the prefix in place, preserving door order and the untouched tail.
                    int kept = 0;
                    for (int i = 0; i <= last; i++)
                    {
                        var pallet = row[i];
                        if (pallet.Club == club) delivered.Add(pallet.Id);
                        else
                        {
                            if (kept == stagingSlots) return (fit, Outcome.Infeasible, null);
                            temporary.Add(pallet.Id);
                            row[kept++] = pallet;
                        }
                    }
                    row.RemoveRange(kept, last + 1 - kept);
                }
                stops.Add(new Stop(club, temporary, delivered));
            }
            return (fit, Outcome.Success, stops.AsReadOnly());
        }
    }
}
