using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardPressAccess
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoSolution, Success }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string Destination;
            public readonly int Row;

            // Zero is the door row. Pallets side by side do not obstruct one another.
            public Pallet(string id, string destination, int row)
            {
                Id = id;
                Destination = destination;
                Row = row;
            }
        }

        public sealed class Stop
        {
            public string Destination { get; }
            public IReadOnlyList<string> Temporary { get; }

            internal Stop(string destination, List<string> temporary)
            {
                Destination = destination;
                Temporary = temporary.AsReadOnly();
            }
        }

        // Initial destinations define known stops, even after their last pallet leaves.
        public static (Outcome Status, IReadOnlyList<Stop> Stops) Plan(
            CargoFit.Feature? declared, Pallet[] pallets, string[] route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, Array.Empty<Stop>());
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Incompatible, Array.Empty<Stop>());

            if (pallets == null || route == null)
                return (Outcome.InvalidData, Array.Empty<Stop>());

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var deepest = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (pallet.Row < 0 || string.IsNullOrWhiteSpace(pallet.Id) ||
                    string.IsNullOrWhiteSpace(pallet.Destination) || !ids.Add(pallet.Id))
                    return (Outcome.InvalidData, Array.Empty<Stop>());

                if (!deepest.TryGetValue(pallet.Destination, out int row) || row < pallet.Row)
                    deepest[pallet.Destination] = pallet.Row;
            }

            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (string destination in route)
            {
                if (string.IsNullOrWhiteSpace(destination) || !deepest.ContainsKey(destination))
                    return (Outcome.InvalidData, Array.Empty<Stop>());
                visited.Add(destination);
            }
            if (visited.Count != deepest.Count)
                return (Outcome.NoSolution, Array.Empty<Stop>());

            var load = (Pallet[])pallets.Clone();
            Array.Sort(load, (a, b) => a.Row != b.Row
                ? a.Row.CompareTo(b.Row) : string.CompareOrdinal(a.Id, b.Id));

            // Keep the original order. Only delivered destinations disappear permanently.
            var stops = new List<Stop>();
            foreach (string destination in route)
            {
                var temporary = new List<string>();
                if (deepest.TryGetValue(destination, out int limit))
                {
                    deepest.Remove(destination);
                    foreach (var pallet in load)
                    {
                        if (pallet.Row >= limit) break;
                        if (deepest.ContainsKey(pallet.Destination))
                            temporary.Add(pallet.Id);
                    }
                }
                stops.Add(new Stop(destination, temporary));
            }
            return (Outcome.Success, stops.AsReadOnly());
        }
    }
}
