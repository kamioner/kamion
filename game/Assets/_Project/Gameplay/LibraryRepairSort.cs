using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRepairSort
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Success }

        // First rule wins among known codes. Each unique return ID represents one book.
        public static (Status Outcome, IReadOnlyDictionary<string, IReadOnlyList<string>> Groups) Sort(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Code, string WorkshopId)> priorities,
            IReadOnlyList<(string Id, IReadOnlyList<string> Codes)> returns,
            string manualId, string shelfId, int? maxPerGroup = null)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var groups = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, groups);
            if (fit.Status != CargoFit.Verdict.Compatible) return (Status.Incompatible, groups);

            if (priorities == null || returns == null || maxPerGroup < 0 ||
                string.IsNullOrWhiteSpace(manualId) || string.IsNullOrWhiteSpace(shelfId) ||
                manualId == shelfId)
                return (Status.InvalidData, groups);

            var ranks = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < priorities.Count; i++)
            {
                var rule = priorities[i];
                if (string.IsNullOrWhiteSpace(rule.Code) || string.IsNullOrWhiteSpace(rule.WorkshopId) ||
                    rule.WorkshopId == manualId || rule.WorkshopId == shelfId ||
                    !ranks.TryAdd(rule.Code, i))
                    return (Status.InvalidData, groups);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var batches = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            bool overLimit = false;
            foreach (var book in returns)
            {
                if (string.IsNullOrWhiteSpace(book.Id) || !seen.Add(book.Id) || book.Codes == null)
                    return (Status.InvalidData, groups);

                int best = priorities.Count;
                bool unknown = false;
                foreach (string code in book.Codes)
                {
                    if (string.IsNullOrWhiteSpace(code)) return (Status.InvalidData, groups);
                    if (ranks.TryGetValue(code, out int rank)) best = Math.Min(best, rank);
                    else unknown = true;
                }

                string destination = unknown ? manualId :
                    best == priorities.Count ? shelfId : priorities[best].WorkshopId;
                if (!batches.TryGetValue(destination, out var ids))
                    batches.Add(destination, ids = new List<string>());

                // Keep validating later records even when the batch cannot fit.
                if (ids.Count >= maxPerGroup) overLimit = true;
                else ids.Add(book.Id);
            }

            if (overLimit) return (Status.NoSolution, groups);
            foreach (var batch in batches)
            {
                batch.Value.Sort(StringComparer.Ordinal);
                groups.Add(batch.Key, batch.Value.AsReadOnly());
            }
            return (Status.Success, groups);
        }
    }
}
