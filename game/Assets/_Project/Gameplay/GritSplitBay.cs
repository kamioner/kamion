using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritSplitBay
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoSpace, Partial, Complete }

        // Snapshot at unloading time. FreeKg is already net of existing stock.
        // InvalidInput has no meaningful remainder. Other refusals retain the full load.
        public static (Outcome Status, IReadOnlyList<(string Id, long Kg)> Drops, long RemainingKg)
            Plan(CargoFit.Feature? declared, string materialId, long loadKg,
                IReadOnlyList<(string Id, string MaterialId, long FreeKg)> bays)
        {
            var empty = Array.Empty<(string Id, long Kg)>();
            var invalid = (Outcome.InvalidInput, empty, 0L);
            if (loadKg < 0 || !ValidId(materialId) || bays == null)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bay in bays)
            {
                if (!ValidId(bay.Id) || !ValidId(bay.MaterialId) ||
                    bay.FreeKg < 0 || !ids.Add(bay.Id))
                    return invalid;
            }

            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, empty, loadKg);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Incompatible, empty, loadKg);

            var candidates = new List<(string Id, long FreeKg)>();
            foreach (var bay in bays)
                if (bay.MaterialId == materialId && bay.FreeKg > 0)
                    candidates.Add((bay.Id, bay.FreeKg));

            // The largest k bays hold at least as much as any other k bays.
            candidates.Sort((a, b) =>
            {
                int bySpace = b.FreeKg.CompareTo(a.FreeKg);
                return bySpace != 0 ? bySpace : string.CompareOrdinal(a.Id, b.Id);
            });

            var drops = new List<(string Id, long Kg)>();
            long remaining = loadKg;
            foreach (var bay in candidates)
            {
                if (remaining == 0) break;
                // Never sum capacities. Each subtraction is bounded by the remaining load.
                long kg = Math.Min(remaining, bay.FreeKg);
                drops.Add((bay.Id, kg));
                remaining -= kg;
            }

            var status = remaining == 0 ? Outcome.Complete :
                drops.Count == 0 ? Outcome.NoSpace : Outcome.Partial;
            return (status, drops.AsReadOnly(), remaining);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
