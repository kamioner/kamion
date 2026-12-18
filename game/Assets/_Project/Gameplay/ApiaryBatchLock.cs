using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ApiaryBatchLock
    {
        public readonly struct Drum
        {
            public readonly string Id, ApiaryId, VarietyId;

            public Drum(string id, string apiaryId, string varietyId)
            {
                Id = id;
                ApiaryId = apiaryId;
                VarietyId = varietyId;
            }
        }

        public readonly struct Assignment
        {
            public readonly string DrumId, BatchId;

            public Assignment(string drumId, string batchId)
            {
                DrumId = drumId;
                BatchId = batchId;
            }
        }

        public enum Outcome { Skipped, InvalidData, Conflict, Ready }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Assignment> Assignments;
            public readonly IReadOnlyList<string> MixedBatches, UnassignedDrums, MultipleBatchDrums;

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<Assignment> assignments = null, List<string> mixed = null,
                List<string> missing = null, List<string> multiple = null)
            {
                Fit = fit;
                Status = status;
                Assignments = assignments?.ToArray() ?? Array.Empty<Assignment>();
                MixedBatches = mixed?.ToArray() ?? Array.Empty<string>();
                UnassignedDrums = missing?.ToArray() ?? Array.Empty<string>();
                MultipleBatchDrums = multiple?.ToArray() ?? Array.Empty<string>();
            }
        }

        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Drum> drums,
            IReadOnlyList<Assignment> manifest)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Skipped);
            if (drums == null || manifest == null)
                return new Result(fit, Outcome.InvalidData);

            var varieties = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var drum in drums)
            {
                if (string.IsNullOrWhiteSpace(drum.Id) || string.IsNullOrWhiteSpace(drum.ApiaryId) ||
                    string.IsNullOrWhiteSpace(drum.VarietyId) || !varieties.TryAdd(drum.Id, drum.VarietyId))
                    return new Result(fit, Outcome.InvalidData);
            }

            var firstBatch = new Dictionary<string, string>(StringComparer.Ordinal);
            var firstVariety = new Dictionary<string, string>(StringComparer.Ordinal);
            var multiple = new HashSet<string>(StringComparer.Ordinal);
            var mixed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in manifest)
            {
                if (string.IsNullOrWhiteSpace(row.DrumId) || string.IsNullOrWhiteSpace(row.BatchId) ||
                    !varieties.TryGetValue(row.DrumId, out var variety))
                    return new Result(fit, Outcome.InvalidData);

                // Every listed batch participates in the variety check, even for disputed drums.
                if (!firstBatch.TryAdd(row.DrumId, row.BatchId) && firstBatch[row.DrumId] != row.BatchId)
                    multiple.Add(row.DrumId);
                if (!firstVariety.TryAdd(row.BatchId, variety) && firstVariety[row.BatchId] != variety)
                    mixed.Add(row.BatchId);
            }

            var assignments = new List<Assignment>();
            var missing = new List<string>();
            foreach (var id in varieties.Keys)
            {
                if (!firstBatch.TryGetValue(id, out var batch))
                    missing.Add(id);
                else if (!multiple.Contains(id))
                    assignments.Add(new Assignment(id, batch));
            }

            assignments.Sort((a, b) => string.CompareOrdinal(a.DrumId, b.DrumId));
            missing.Sort(StringComparer.Ordinal);
            var status = mixed.Count == 0 && multiple.Count == 0 && missing.Count == 0
                ? Outcome.Ready : Outcome.Conflict;
            return new Result(fit, status, assignments, Sorted(mixed), missing, Sorted(multiple));
        }

        static List<string> Sorted(HashSet<string> ids)
        {
            var sorted = new List<string>(ids);
            sorted.Sort(StringComparer.Ordinal);
            return sorted;
        }
    }
}
