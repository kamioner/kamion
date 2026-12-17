using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class BikeGroupBooking
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoFullMatch, Assigned }

        // Each accepted ID denotes one available bike. An empty group is fully matched.
        public static (Outcome Status, IReadOnlyDictionary<string, string> BikesByParticipant) Assign(
            CargoFit.Feature? declared, params (string Participant, string[] Bikes)[] group)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);
            if (group == null) return (Outcome.InvalidInput, null);

            var options = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var (person, bikes) in group)
            {
                if (string.IsNullOrWhiteSpace(person) || options.ContainsKey(person) || bikes == null)
                    return (Outcome.InvalidInput, null);

                var accepted = new SortedSet<string>(StringComparer.Ordinal);
                foreach (string bike in bikes)
                {
                    if (string.IsNullOrWhiteSpace(bike)) return (Outcome.InvalidInput, null);
                    accepted.Add(bike);
                }
                options.Add(person, accepted);
            }

            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            var assigned = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string person in options.Keys)
            {
                // A prefix without a full matching makes the whole group impossible.
                if (!Augment(person, options, owner, assigned)) return (Outcome.NoFullMatch, null);
            }
            return (Outcome.Assigned, new ReadOnlyDictionary<string, string>(assigned));
        }

        // Breadth-first search for an alternating path ending at a free bike.
        private static bool Augment(string start, SortedDictionary<string, SortedSet<string>> options,
            Dictionary<string, string> owner, Dictionary<string, string> assigned)
        {
            var via = new Dictionary<string, string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                string person = queue.Dequeue();
                foreach (string bike in options[person])
                {
                    if (via.ContainsKey(bike)) continue;
                    via.Add(bike, person);
                    if (owner.TryGetValue(bike, out string current))
                    {
                        queue.Enqueue(current);
                        continue;
                    }

                    string next = bike;
                    while (true)
                    {
                        string rider = via[next];
                        assigned.TryGetValue(rider, out string previous);
                        owner[next] = rider;
                        assigned[rider] = next;
                        if (rider == start) return true;
                        next = previous;
                    }
                }
            }
            return false;
        }
    }
}
