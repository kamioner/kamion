using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class BirdingLensCustody
    {
        public enum Kind { LensCap, RainFilter }
        public enum Outcome { InvalidData, SenderMismatch, Completed }

        public readonly struct Item
        {
            public readonly string Id;
            public readonly Kind Type;
            public readonly string Location;

            public Item(string id, Kind type, string location)
            {
                Id = id;
                Type = type;
                Location = location;
            }
        }

        public readonly struct Transfer
        {
            public readonly long Minute;
            public readonly string ItemId, From, To;

            public Transfer(long minute, string itemId, string from, string to)
            {
                Minute = minute;
                ItemId = itemId;
                From = from;
                To = to;
            }
        }

        // Locations contains the vehicle, base and towers. All use the same ID space.
        // Events must be chronological. ErrorIndex is zero-based, null outside the log.
        public static (CargoFit.Verdict Verdict, Outcome? Status, int? ErrorIndex,
            IReadOnlyDictionary<string, Item> State) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> locations,
            IReadOnlyList<Item> manifest, IReadOnlyList<Transfer> events)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null, null);

            if (locations == null || manifest == null || events == null)
                return (verdict, Outcome.InvalidData, null, null);

            var sites = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in locations)
                if (!ValidId(id) || !sites.Add(id))
                    return (verdict, Outcome.InvalidData, null, null);

            var state = new SortedDictionary<string, Item>(StringComparer.Ordinal);
            foreach (var item in manifest)
            {
                if (!ValidId(item.Id) || state.ContainsKey(item.Id) || !sites.Contains(item.Location)
                    || (item.Type != Kind.LensCap && item.Type != Kind.RainFilter))
                    return (verdict, Outcome.InvalidData, null, null);
                state.Add(item.Id, item);
            }

            var snapshot = new ReadOnlyDictionary<string, Item>(state);
            long previous = 0;
            for (int i = 0; i < events.Count; i++)
            {
                var move = events[i];
                if (move.Minute < previous || !sites.Contains(move.From) || !sites.Contains(move.To)
                    || move.From == move.To || move.ItemId == null
                    || !state.TryGetValue(move.ItemId, out var item))
                    return (verdict, Outcome.InvalidData, i, null);

                if (item.Location != move.From)
                    return (verdict, Outcome.SenderMismatch, i, snapshot);

                state[item.Id] = new Item(item.Id, item.Type, move.To);
                previous = move.Minute;
            }
            return (verdict, Outcome.Completed, null, snapshot);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
