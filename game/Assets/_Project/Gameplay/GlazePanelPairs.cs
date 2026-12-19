using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazePanelPairs
    {
        public enum Side { Left, Right }

        public readonly struct Carton
        {
            public readonly string Id;
            public readonly string Motif;
            public readonly string Shade;
            public readonly Side Panel;

            public Carton(string id, string motif, string shade, Side panel)
            {
                Id = id;
                Motif = motif;
                Shade = shade;
                Panel = panel;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string LeftId, string RightId)> Pairs { get; }
            public IReadOnlyList<string> OrphanIds { get; }

            internal Result(List<(string, string)> pairs, List<string> orphans)
            {
                Pairs = pairs.AsReadOnly();
                OrphanIds = orphans.AsReadOnly();
            }
        }

        // Pairs follow left ID order. Orphans follow global ID order.
        public static (CargoFit.Verdict Status, Result Value) Match(
            CargoFit.Feature? declared, IEnumerable<Carton> cartons)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (cartons == null) throw new ArgumentNullException(nameof(cartons));

            var ordered = new SortedDictionary<string, Carton>(StringComparer.Ordinal);
            foreach (var carton in cartons)
            {
                if (string.IsNullOrWhiteSpace(carton.Id) ||
                    string.IsNullOrWhiteSpace(carton.Motif) ||
                    string.IsNullOrWhiteSpace(carton.Shade))
                    throw new ArgumentException("Missing carton, motif or shade ID.", nameof(cartons));
                if (carton.Panel != Side.Left && carton.Panel != Side.Right)
                    throw new ArgumentOutOfRangeException(nameof(cartons), carton.Panel, "Invalid panel side.");
                ordered.Add(carton.Id, carton);
            }

            var rights = new Dictionary<(string, string), Queue<string>>();
            foreach (var carton in ordered.Values)
            {
                if (carton.Panel != Side.Right) continue;
                var key = (carton.Motif, carton.Shade);
                if (!rights.TryGetValue(key, out var queue))
                    rights.Add(key, queue = new Queue<string>());
                queue.Enqueue(carton.Id);
            }

            var pairs = new List<(string, string)>();
            var orphans = new List<string>();
            foreach (var carton in ordered.Values)
            {
                if (carton.Panel == Side.Right) continue;
                if (rights.TryGetValue((carton.Motif, carton.Shade), out var queue) && queue.Count > 0)
                    pairs.Add((carton.Id, queue.Dequeue()));
                else
                    orphans.Add(carton.Id);
            }
            foreach (var queue in rights.Values) orphans.AddRange(queue);
            orphans.Sort(StringComparer.Ordinal);
            return (status, new Result(pairs, orphans));
        }
    }
}
