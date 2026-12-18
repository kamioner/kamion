using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryDecant
    {
        public readonly struct Drum
        {
            public readonly string Id, Variety;
            public readonly long Grams;

            public Drum(string id, string variety, long grams)
                => (Id, Variety, Grams) = (id, variety, grams);
        }

        public readonly struct Tank
        {
            public readonly string Id, Variety;
            public readonly long Capacity, Grams;

            public Tank(string id, long capacity, string variety = null, long grams = 0)
                => (Id, Capacity, Variety, Grams) = (id, capacity, variety, grams);
        }

        public readonly struct Flow
        {
            public readonly string DrumId, TankId;
            public readonly long Grams;

            internal Flow(string drumId, string tankId, long grams)
                => (DrumId, TankId, Grams) = (drumId, tankId, grams);
        }

        public static (CargoFit.Verdict Status, IReadOnlyList<Flow> Flows,
            IReadOnlyDictionary<string, long> Remaining) Run(CargoFit.Feature? declared,
            IReadOnlyList<Drum> delivery, IReadOnlyList<Tank> tanks)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var remaining = new Dictionary<string, long>(StringComparer.Ordinal);
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Flow>(), remaining);

            if (delivery == null) throw new ArgumentNullException(nameof(delivery));
            if (tanks == null) throw new ArgumentNullException(nameof(tanks));
            foreach (var drum in delivery)
            {
                if (string.IsNullOrWhiteSpace(drum.Id) || string.IsNullOrWhiteSpace(drum.Variety)
                    || drum.Grams <= 0 || remaining.ContainsKey(drum.Id))
                    throw new ArgumentException("Invalid or duplicate drum.", nameof(delivery));
                remaining.Add(drum.Id, drum.Grams);
            }

            var sorted = new List<Tank>(tanks);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            var empty = new LinkedList<Tank>();
            var byVariety = new Dictionary<string, LinkedList<Tank>>(StringComparer.Ordinal);
            string previous = null;
            foreach (var tank in sorted)
            {
                if (string.IsNullOrWhiteSpace(tank.Id) || tank.Id == previous ||
                    tank.Capacity <= 0 || tank.Grams < 0 || tank.Grams > tank.Capacity ||
                    (tank.Grams == 0 ? !string.IsNullOrEmpty(tank.Variety) : string.IsNullOrWhiteSpace(tank.Variety)))
                    throw new ArgumentException("Invalid or duplicate tank.", nameof(tanks));
                previous = tank.Id;
                if (tank.Grams == 0) empty.AddLast(tank);
                else if (tank.Grams < tank.Capacity) Matching(tank.Variety).AddLast(tank);
            }

            var flows = new List<Flow>();
            foreach (var drum in delivery)
            {
                var matching = Matching(drum.Variety);
                long left = drum.Grams;
                while (left > 0 && (matching.Count > 0 || empty.Count > 0))
                {
                    var source = matching.Count > 0 ? matching : empty;
                    var tank = source.First.Value;
                    source.RemoveFirst();
                    long amount = Math.Min(left, tank.Capacity - tank.Grams);
                    flows.Add(new Flow(drum.Id, tank.Id, amount));
                    left -= amount;
                    long filled = checked(tank.Grams + amount);
                    // A partially used tank must stay first for the next delivery.
                    if (filled < tank.Capacity)
                        matching.AddFirst(new Tank(tank.Id, tank.Capacity, drum.Variety, filled));
                }
                remaining[drum.Id] = left;
            }
            return (status, flows, remaining);

            LinkedList<Tank> Matching(string variety)
            {
                if (!byVariety.TryGetValue(variety, out var queue))
                    byVariety.Add(variety, queue = new LinkedList<Tank>());
                return queue;
            }
        }
    }
}
