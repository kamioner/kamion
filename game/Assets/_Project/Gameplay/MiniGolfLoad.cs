using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MiniGolfLoad
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string Destination;

            public Pallet(string id, string destination)
            {
                Id = id;
                Destination = destination;
            }
        }

        public sealed class Stop
        {
            public string Id { get; }
            // Both lists run from the doors towards the back.
            public IReadOnlyList<string> TemporaryIds { get; }
            public int TemporaryCount => TemporaryIds.Count;
            public IReadOnlyList<string> RemainingIds { get; }

            internal Stop(string id, List<string> temporary, List<Pallet> row)
            {
                Id = id;
                TemporaryIds = temporary.AsReadOnly();
                RemainingIds = row.ConvertAll(p => p.Id).AsReadOnly();
            }
        }

        // Each stop ID defines one destination. Invalid manifests throw before unloading.
        public static (CargoFit.Verdict Status, IReadOnlyList<Stop> Stops) Plan(
            CargoFit.Feature? declared, IReadOnlyList<Pallet> fromDoors, IReadOnlyList<string> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (fromDoors == null) throw new ArgumentNullException(nameof(fromDoors));
            if (route == null) throw new ArgumentNullException(nameof(route));

            var destinations = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in route)
                if (string.IsNullOrWhiteSpace(id) || !destinations.Add(id))
                    throw new ArgumentException("Expected unique nonblank stop IDs.", nameof(route));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var row = new List<Pallet>();
            foreach (var pallet in fromDoors)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Expected unique nonblank pallet IDs.", nameof(fromDoors));
                if (!destinations.Contains(pallet.Destination))
                    throw new ArgumentException("Unknown pallet destination.", nameof(fromDoors));
                row.Add(pallet);
            }

            var stops = new List<Stop>();
            foreach (string id in route)
            {
                int deepest = row.FindLastIndex(p => p.Destination == id);
                var temporary = new List<string>();
                for (int i = 0; i < deepest; i++)
                    if (row[i].Destination != id) temporary.Add(row[i].Id);

                // Stable removal leaves the blockers in their restored order.
                row.RemoveAll(p => p.Destination == id);
                stops.Add(new Stop(id, temporary, row));
            }
            return (fit.Status, stops.AsReadOnly());
        }
    }
}
