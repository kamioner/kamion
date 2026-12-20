using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryTrace
    {
        public readonly struct Link
        {
            public readonly string PlantationId;
            public readonly string BatchId;
            public readonly string PalletId;

            public Link(string plantationId, string batchId, string palletId)
            {
                PlantationId = plantationId;
                BatchId = batchId;
                PalletId = palletId;
            }
        }

        public sealed class Result
        {
            public readonly IReadOnlyList<string> HeldPallets;
            public readonly IReadOnlyList<string> BatchesToInspect;
            public readonly IReadOnlyList<string> UnknownBatches;

            internal Result(SortedSet<string> held, SortedSet<string> inspect, SortedSet<string> unknown)
            {
                HeldPallets = new List<string>(held).AsReadOnly();
                BatchesToInspect = new List<string>(inspect).AsReadOnly();
                UnknownBatches = new List<string>(unknown).AsReadOnly();
            }
        }

        // A batch ID identifies one plantation within the trip. Repeated links are idempotent.
        // Ineligible equipment returns no result. Malformed eligible inputs throw ArgumentException.
        public static (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing, Result Trace)
            Check(CargoFit.Feature? declared, IReadOnlyList<Link> links, IReadOnlyList<string> reported)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, fit.Missing, null);

            if (links == null) throw new ArgumentNullException(nameof(links));
            if (reported == null) throw new ArgumentNullException(nameof(reported));

            var complaints = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in reported)
            {
                ValidateId(id, nameof(reported));
                complaints.Add(id);
            }

            var sources = new Dictionary<string, string>(StringComparer.Ordinal);
            var held = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var link in links)
            {
                ValidateId(link.PlantationId, nameof(link.PlantationId));
                ValidateId(link.BatchId, nameof(link.BatchId));
                ValidateId(link.PalletId, nameof(link.PalletId));
                if (sources.TryGetValue(link.BatchId, out string source) && source != link.PlantationId)
                    throw new ArgumentException("Conflicting plantations for one batch.", nameof(links));
                sources[link.BatchId] = link.PlantationId;
                if (complaints.Contains(link.BatchId)) held.Add(link.PalletId);
            }

            // Freeze the pallet selection before looking for neighbours.
            var inspect = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var link in links)
                if (held.Contains(link.PalletId) && !complaints.Contains(link.BatchId))
                    inspect.Add(link.BatchId);

            var unknown = new SortedSet<string>(complaints, StringComparer.Ordinal);
            unknown.ExceptWith(sources.Keys);
            return (fit.Status, fit.Missing, new Result(held, inspect, unknown));
        }

        static bool HasControl(string id)
        {
            foreach (char c in id)
                if (char.IsControl(c)) return true;
            return false;
        }

        static void ValidateId(string id, string field)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || HasControl(id))
                throw new ArgumentException("Invalid identifier.", field);
        }
    }
}
