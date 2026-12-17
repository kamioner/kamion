using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryCertificateScope
    {
        public enum Coverage { NotChecked, InvalidInput, Gap, Complete }

        public readonly struct Certificate
        {
            public readonly string Id, FractionId;
            public readonly long FirstBatch, LastBatch, FromMinute, UntilMinute;

            public Certificate(string id, string fractionId, long firstBatch, long lastBatch,
                long fromMinute, long untilMinute)
            {
                Id = id;
                FractionId = fractionId;
                FirstBatch = firstBatch;
                LastBatch = lastBatch;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
            }
        }

        // Batch bounds are inclusive. FirstMissing has a value only for Gap.
        public static (CargoFit.Verdict Fit, Coverage Status, long? FirstMissing) Check(
            CargoFit.Feature? declared, string fractionId, long firstBatch, long lastBatch,
            long pickupMinute, IReadOnlyList<Certificate> certificates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Coverage.NotChecked, null);

            if (string.IsNullOrWhiteSpace(fractionId) || firstBatch < 0 ||
                lastBatch < firstBatch || pickupMinute < 0 || certificates == null)
                return (fit, Coverage.InvalidInput, null);

            var active = new List<Certificate>();
            foreach (var c in certificates)
            {
                if (string.IsNullOrWhiteSpace(c.Id) || string.IsNullOrWhiteSpace(c.FractionId) ||
                    c.FirstBatch < 0 || c.LastBatch < c.FirstBatch ||
                    c.FromMinute < 0 || c.UntilMinute <= c.FromMinute)
                    return (fit, Coverage.InvalidInput, null);

                if (string.Equals(c.FractionId, fractionId, StringComparison.Ordinal) &&
                    c.FromMinute <= pickupMinute && pickupMinute < c.UntilMinute &&
                    c.LastBatch >= firstBatch && c.FirstBatch <= lastBatch)
                    active.Add(c);
            }

            active.Sort((a, b) =>
            {
                int order = a.FirstBatch.CompareTo(b.FirstBatch);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            long next = firstBatch;
            foreach (var c in active)
            {
                if (c.FirstBatch > next) break;
                if (c.LastBatch < next) continue;
                // Stop before incrementing a possible long.MaxValue.
                if (c.LastBatch >= lastBatch) return (fit, Coverage.Complete, null);
                next = checked(c.LastBatch + 1);
            }
            return (fit, Coverage.Gap, next);
        }
    }
}
