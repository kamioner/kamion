using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryBatchTrace
    {
        public enum Outcome { NotChecked, InvalidInput, NoShipments, Found }

        // Each shipment may use several batches. All batches must be declared once.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<string> ShipmentIds) Trace(
            CargoFit.Feature? declared, string disputedBatch,
            IReadOnlyList<string> batches,
            IReadOnlyList<(string Ingredient, string Blend)> links,
            IReadOnlyList<(string Shipment, string Batch)> loads)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            var empty = Array.Empty<string>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotChecked, empty);

            var invalid = (fit, Outcome.InvalidInput, empty);
            if (batches == null || links == null || loads == null || string.IsNullOrWhiteSpace(disputedBatch))
                return invalid;

            var graph = new Dictionary<string, Batch>(StringComparer.Ordinal);
            foreach (string id in batches)
            {
                if (string.IsNullOrWhiteSpace(id) || graph.ContainsKey(id)) return invalid;
                graph.Add(id, new Batch());
            }
            if (!graph.TryGetValue(disputedBatch, out var source)) return invalid;
            source.Affected = true;

            foreach (var (ingredient, blend) in links)
            {
                if (ingredient == null || blend == null ||
                    !graph.TryGetValue(ingredient, out var from) ||
                    !graph.TryGetValue(blend, out var to)) return invalid;
                if (to.Pending == int.MaxValue) return invalid;
                from.Blends.Add(to);
                to.Pending++;
            }

            // Topological order propagates the flag once and catches disconnected cycles.
            var ready = new Queue<Batch>();
            foreach (var batch in graph.Values)
                if (batch.Pending == 0) ready.Enqueue(batch);

            int remaining = graph.Count;
            while (ready.Count > 0)
            {
                var batch = ready.Dequeue();
                remaining--;
                foreach (var blend in batch.Blends)
                {
                    blend.Affected |= batch.Affected;
                    if (--blend.Pending == 0) ready.Enqueue(blend);
                }
            }
            if (remaining != 0) return invalid;

            var ids = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var (shipment, batchId) in loads)
            {
                if (string.IsNullOrWhiteSpace(shipment) || batchId == null ||
                    !graph.TryGetValue(batchId, out var batch)) return invalid;
                if (batch.Affected) ids.Add(shipment);
            }
            if (ids.Count == 0) return (fit, Outcome.NoShipments, empty);
            return (fit, Outcome.Found, new List<string>(ids).AsReadOnly());
        }

        private sealed class Batch
        {
            public readonly List<Batch> Blends = new List<Batch>();
            public int Pending;
            public bool Affected;
        }
    }
}
