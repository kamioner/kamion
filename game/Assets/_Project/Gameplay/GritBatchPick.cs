using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritBatchPick
    {
        public enum Outcome { NotPlanned, InvalidInput, OutsideWindow, Shortage, Filled }

        public readonly struct Batch
        {
            public readonly string Id, MaterialId;
            public readonly long DeliveredMinute, AvailableKg;
            public readonly bool QualityHold;

            public Batch(string id, string materialId, long deliveredMinute, long availableKg, bool qualityHold)
            {
                Id = id;
                MaterialId = materialId;
                DeliveredMinute = deliveredMinute;
                AvailableKg = availableKg;
                QualityHold = qualityHold;
            }
        }

        // MissingKg is defined only for a completed allocation (Filled or Shortage).
        public static (CargoFit.Verdict Fit, Outcome Status,
            IReadOnlyList<(string BatchId, long Kg)> Picks, long? MissingKg) Plan(
            CargoFit.Feature? declared, string materialId, long requestedKg, IReadOnlyList<Batch> batches,
            long startMinute, long durationMinutes, long openMinute, long closeMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            var empty = Array.Empty<(string, long)>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotPlanned, empty, null);

            if (string.IsNullOrWhiteSpace(materialId) || requestedKg < 0 || batches == null ||
                openMinute < 0 || closeMinute <= openMinute || startMinute < 0 ||
                durationMinutes < 0 || durationMinutes > long.MaxValue - startMinute)
                return (fit, Outcome.InvalidInput, empty, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Batch>();
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    string.IsNullOrWhiteSpace(batch.MaterialId) ||
                    batch.DeliveredMinute < 0 || batch.AvailableKg < 0)
                    return (fit, Outcome.InvalidInput, empty, null);

                if (!batch.QualityHold && batch.MaterialId == materialId &&
                    batch.DeliveredMinute <= startMinute && batch.AvailableKg > 0)
                    eligible.Add(batch);
            }

            if (startMinute < openMinute || startMinute >= closeMinute ||
                startMinute + durationMinutes > closeMinute)
                return (fit, Outcome.OutsideWindow, empty, null);

            eligible.Sort((left, right) =>
            {
                int time = left.DeliveredMinute.CompareTo(right.DeliveredMinute);
                return time != 0 ? time : string.CompareOrdinal(left.Id, right.Id);
            });

            // Subtract bounded picks instead of summing potentially overflowing stock.
            var picks = new List<(string, long)>();
            long remaining = requestedKg;
            foreach (var batch in eligible)
            {
                if (remaining == 0) break;
                long kg = Math.Min(remaining, batch.AvailableKg);
                picks.Add((batch.Id, kg));
                remaining -= kg;
            }
            return (fit, remaining == 0 ? Outcome.Filled : Outcome.Shortage, picks.AsReadOnly(), remaining);
        }
    }
}
