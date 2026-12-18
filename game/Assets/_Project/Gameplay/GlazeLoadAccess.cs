using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazeLoadAccess
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StopId;

            public Pallet(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public readonly struct Blockage
        {
            public readonly string BlockerId;
            public readonly string FirstBlockedId;

            public Blockage(string blockerId, string firstBlockedId)
            {
                BlockerId = blockerId;
                FirstBlockedId = firstBlockedId;
            }
        }

        // Null means CargoFit did not authorize analysis. An empty list means clear access.
        // Rows and pallets retain input order, from the doors inward.
        public static (CargoFit.Verdict Status, IReadOnlyList<Blockage> Blockages) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> stops,
            IReadOnlyList<IReadOnlyList<Pallet>> rows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stops == null) throw new ArgumentNullException(nameof(stops));
            if (rows == null) throw new ArgumentNullException(nameof(rows));

            var order = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                string id = stops[i];
                if (string.IsNullOrWhiteSpace(id) || !order.TryAdd(id, i))
                    throw new ArgumentException("Missing or duplicate stop ID.", nameof(stops));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<Blockage>();
            var deeper = new Stack<(string Id, int Stop)>();
            foreach (var row in rows)
            {
                if (row == null) throw new ArgumentException("Missing row.", nameof(rows));
                deeper.Clear();
                int start = result.Count;
                for (int i = checked(row.Count - 1); i >= 0; i--)
                {
                    var pallet = row[i];
                    if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                        throw new ArgumentException("Missing or duplicate pallet ID.", nameof(rows));
                    if (string.IsNullOrWhiteSpace(pallet.StopId) ||
                        !order.TryGetValue(pallet.StopId, out int stop))
                        throw new ArgumentException("Missing or unknown destination.", nameof(rows));

                    // A nearer pallet at an equal or earlier stop supersedes a deeper
                    // candidate for every pallet still to be checked.
                    while (deeper.Count > 0 && deeper.Peek().Stop >= stop)
                        deeper.Pop();
                    if (deeper.Count > 0)
                        result.Add(new Blockage(pallet.Id, deeper.Peek().Id));
                    deeper.Push((pallet.Id, stop));
                }
                result.Reverse(start, result.Count - start);
            }
            return (fit.Status, result.AsReadOnly());
        }
    }
}
