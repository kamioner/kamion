using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardRailPairs
    {
        public enum Side { Left, Right }

        public readonly struct Rail
        {
            public readonly string Id;
            public readonly Side Side;
            public readonly string Profile;
            public readonly int LengthMm;

            public Rail(string id, Side side, string profile, int lengthMm)
            {
                Id = id;
                Side = side;
                Profile = profile;
                LengthMm = lengthMm;
            }
        }

        public readonly struct Pair
        {
            public readonly Rail Left;
            public readonly Rail Right;

            internal Pair(Rail left, Rail right)
            {
                Left = left;
                Right = right;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public IReadOnlyList<Pair> Pairs { get; }
            public IReadOnlyList<Rail> Remaining { get; }

            internal Result(CargoFit.Verdict verdict, List<Pair> pairs, List<Rail> remaining)
            {
                Verdict = verdict;
                Pairs = pairs.AsReadOnly();
                Remaining = remaining.AsReadOnly();
            }
        }

        // A blocked course never inspects the manifest. Invalid rows on an eligible
        // course throw, while valid unmatched rails stay in Remaining.
        public static Result Match(IReadOnlyList<Rail> rails, CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var pairs = new List<Pair>();
            var remaining = new List<Rail>();
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, pairs, remaining);

            if (rails == null) throw new ArgumentNullException(nameof(rails));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[rails.Count];
            for (int i = 0; i < order.Length; i++)
            {
                Rail rail = rails[i];
                if (string.IsNullOrWhiteSpace(rail.Id) || !ids.Add(rail.Id))
                    throw new ArgumentException($"Missing or duplicate ID at {i}.", nameof(rails));
                if (string.IsNullOrWhiteSpace(rail.Profile))
                    throw new ArgumentException($"Missing profile at {i}.", nameof(rails));
                if (rail.LengthMm <= 0 || (rail.Side != Side.Left && rail.Side != Side.Right))
                    throw new ArgumentOutOfRangeException(nameof(rails), $"Invalid length or side at {i}.");
                order[i] = i;
            }

            // FIFO in ordinal ID order pairs the nth left with the nth right.
            Array.Sort(order, (a, b) => string.CompareOrdinal(rails[a].Id, rails[b].Id));
            var waiting = new Dictionary<(string Profile, int LengthMm, Side Side), Queue<int>>();
            var partner = new int?[order.Length];
            foreach (int i in order)
            {
                Rail rail = rails[i];
                Side opposite = rail.Side == Side.Left ? Side.Right : Side.Left;
                if (waiting.TryGetValue((rail.Profile, rail.LengthMm, opposite), out var candidates)
                    && candidates.Count > 0)
                {
                    int j = candidates.Dequeue();
                    partner[i] = j;
                    partner[j] = i;
                    continue;
                }

                var key = (rail.Profile, rail.LengthMm, rail.Side);
                if (!waiting.TryGetValue(key, out var queue))
                    waiting.Add(key, queue = new Queue<int>());
                queue.Enqueue(i);
            }

            // Emit each pair at its first input position, even if the right rail came first.
            for (int i = 0; i < partner.Length; i++)
            {
                if (!(partner[i] is int j))
                    remaining.Add(rails[i]);
                else if (i < j)
                    pairs.Add(rails[i].Side == Side.Left
                        ? new Pair(rails[i], rails[j]) : new Pair(rails[j], rails[i]));
            }
            return new Result(verdict, pairs, remaining);
        }
    }
}
