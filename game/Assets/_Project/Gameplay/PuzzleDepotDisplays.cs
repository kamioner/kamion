using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class PuzzleDepotDisplays
    {
        public readonly struct Stand
        {
            public readonly string Id, Edition;
            // Null denotes a new stand in the vehicle, otherwise the initial showroom.
            public readonly string Store;
            public Stand(string id, string edition, string store = null)
                => (Id, Edition, Store) = (id, edition, store);
        }

        public readonly struct Stop
        {
            public readonly string Store;
            public readonly IReadOnlyList<string> Deliver, Collect;
            public Stop(string store, IReadOnlyList<string> deliver, IReadOnlyList<string> collect)
                => (Store, Deliver, Collect) = (store, deliver, collect);
        }

        public enum Outcome { Complete, MissingStand, MissingDemo, MissingReturn, NoSpace }

        public sealed class Load
        {
            public readonly string Store;
            public readonly IReadOnlyList<string> NewStands, Returns;
            public readonly IReadOnlyDictionary<string, int> Demos;

            internal Load(string store, SortedSet<string> fresh, SortedSet<string> returns,
                SortedDictionary<string, int> demos)
            {
                Store = store;
                NewStands = new List<string>(fresh).AsReadOnly();
                Returns = new List<string>(returns).AsReadOnly();
                Demos = new ReadOnlyDictionary<string, int>(
                    new SortedDictionary<string, int>(demos, StringComparer.Ordinal));
            }
        }

        public sealed class Route
        {
            public readonly Outcome Status;
            // On failure AfterStops.Count is the zero-based index of the rejected stop.
            public readonly IReadOnlyList<Load> AfterStops;
            internal Route(Outcome status, List<Load> loads)
                => (Status, AfterStops) = (status, loads.AsReadOnly());
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static void Validate(IReadOnlyList<string> ids, Dictionary<string, string> editions)
        {
            if (ids == null) throw new ArgumentNullException(nameof(ids));
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (!ValidId(id) || !editions.ContainsKey(id) || !seen.Add(id))
                    throw new ArgumentException("Expected distinct known stand IDs.", nameof(ids));
        }

        // Capacity counts stand slots. Demo copies are separate stock by edition.
        // Malformed definitions throw ArgumentException before any stop is processed.
        public static (CargoFit.Verdict Verdict, Route Result) Run(CargoFit.Feature? declared,
            int capacity, IReadOnlyList<Stand> stands, IReadOnlyList<(string Edition, int Count)> stock,
            IReadOnlyList<Stop> stops)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (stands == null) throw new ArgumentNullException(nameof(stands));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var ordinal = StringComparer.Ordinal;
            var editions = new Dictionary<string, string>(ordinal);
            var floor = new Dictionary<string, string>(ordinal);
            var fresh = new SortedSet<string>(ordinal);
            var returns = new SortedSet<string>(ordinal);
            var demos = new SortedDictionary<string, int>(ordinal);
            foreach (var stand in stands)
            {
                if (!ValidId(stand.Id) || !ValidId(stand.Edition) ||
                    (stand.Store != null && !ValidId(stand.Store)))
                    throw new ArgumentException("Invalid stand definition.", nameof(stands));
                editions.Add(stand.Id, stand.Edition);
                if (stand.Store == null) fresh.Add(stand.Id);
                else floor.Add(stand.Id, stand.Store);
            }
            if (fresh.Count > capacity) throw new ArgumentException("Initial load exceeds capacity.", nameof(capacity));
            foreach (var item in stock)
            {
                if (!ValidId(item.Edition) || item.Count < 0)
                    throw new ArgumentException("Invalid demo stock.", nameof(stock));
                demos.Add(item.Edition, item.Count);
            }
            foreach (var stop in stops)
            {
                if (!ValidId(stop.Store)) throw new ArgumentException("Invalid store.", nameof(stops));
                Validate(stop.Deliver, editions);
                Validate(stop.Collect, editions);
            }

            var loads = new List<Load>();
            foreach (var stop in stops)
            {
                var needed = new Dictionary<string, int>(ordinal);
                foreach (string id in stop.Deliver)
                {
                    if (!fresh.Contains(id)) return (verdict, new Route(Outcome.MissingStand, loads));
                    string edition = editions[id];
                    needed.TryGetValue(edition, out int count);
                    needed[edition] = checked(count + 1);
                }
                foreach (var pair in needed)
                    if (!demos.TryGetValue(pair.Key, out int available) || available < pair.Value)
                        return (verdict, new Route(Outcome.MissingDemo, loads));
                foreach (string id in stop.Collect)
                    if (!floor.TryGetValue(id, out string store) || store != stop.Store)
                        return (verdict, new Route(Outcome.MissingReturn, loads));
                if ((long)fresh.Count + returns.Count - stop.Deliver.Count + stop.Collect.Count > capacity)
                    return (verdict, new Route(Outcome.NoSpace, loads));

                foreach (string id in stop.Collect) floor.Remove(id);
                foreach (string id in stop.Deliver)
                {
                    fresh.Remove(id);
                    demos[editions[id]]--;
                    floor.Add(id, stop.Store);
                }
                returns.UnionWith(stop.Collect);
                loads.Add(new Load(stop.Store, fresh, returns, demos));
            }
            return (verdict, new Route(Outcome.Complete, loads));
        }
    }
}
