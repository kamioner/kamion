using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotRecall
    {
        public readonly struct Pack
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Contents;

            public Pack(string id, params string[] contents)
            {
                Id = id;
                Contents = contents;
            }
        }

        public readonly struct Hold
        {
            public readonly string PalletId;
            public readonly IReadOnlyList<string> DefectiveSheetIds;

            internal Hold(string palletId, SortedSet<string> causes)
            {
                PalletId = palletId;
                DefectiveSheetIds = new List<string>(causes).AsReadOnly();
            }
        }

        // Defects are inspection events. Each sheet explains a hold only once.
        // Invalid definitions or references throw before any holds are returned.
        public static (CargoFit.Verdict Status, IReadOnlyList<Hold> Holds) Trace(
            CargoFit.Feature? declared,
            IEnumerable<(string Id, string EditionId)> sheets,
            IEnumerable<Pack> boxes, IEnumerable<Pack> cartons, IEnumerable<Pack> pallets,
            IEnumerable<string> defectiveSheetIds)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (sheets == null) throw new ArgumentNullException(nameof(sheets));
            if (defectiveSheetIds == null) throw new ArgumentNullException(nameof(defectiveSheetIds));

            // Edition is descriptive only. Trace actual contents across each level.
            var causes = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var sheet in sheets)
            {
                ValidateId(sheet.Id, nameof(sheets));
                ValidateId(sheet.EditionId, nameof(sheets));
                causes.Add(sheet.Id, new SortedSet<string>(StringComparer.Ordinal));
            }

            foreach (string id in defectiveSheetIds)
            {
                ValidateId(id, nameof(defectiveSheetIds));
                if (!causes.TryGetValue(id, out var reasons))
                    throw new ArgumentException($"Unknown sheet: {id}", nameof(defectiveSheetIds));
                reasons.Add(id);
            }

            causes = Propagate(boxes, causes, nameof(boxes));
            causes = Propagate(cartons, causes, nameof(cartons));
            causes = Propagate(pallets, causes, nameof(pallets));

            var holds = new List<Hold>();
            foreach (var pallet in causes)
                if (pallet.Value.Count != 0)
                    holds.Add(new Hold(pallet.Key, pallet.Value));
            holds.Sort((a, b) => string.CompareOrdinal(a.PalletId, b.PalletId));
            return (fit.Status, holds.AsReadOnly());
        }

        private static Dictionary<string, SortedSet<string>> Propagate(
            IEnumerable<Pack> packs, Dictionary<string, SortedSet<string>> children, string level)
        {
            if (packs == null) throw new ArgumentNullException(level);
            var result = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var pack in packs)
            {
                ValidateId(pack.Id, level);
                if (pack.Contents == null || pack.Contents.Count == 0)
                    throw new ArgumentException($"Empty pack: {pack.Id}", level);

                var reasons = new SortedSet<string>(StringComparer.Ordinal);
                result.Add(pack.Id, reasons);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string id in pack.Contents)
                {
                    ValidateId(id, level);
                    if (!seen.Add(id))
                        throw new ArgumentException($"Duplicate link: {pack.Id} -> {id}", level);
                    if (!children.TryGetValue(id, out var childReasons))
                        throw new ArgumentException($"Unknown link: {pack.Id} -> {id}", level);
                    reasons.UnionWith(childReasons);
                }
            }
            return result;
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", parameter);
        }
    }
}
