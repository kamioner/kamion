using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryProbeGap
    {
        public enum Outcome { InvalidData, Feasible, Infeasible }

        public readonly struct Batch
        {
            public readonly string Id, ProbeId;
            public readonly long From, Until, ToleranceMinutes;

            public Batch(string id, string probeId, long from, long until, long toleranceMinutes)
            {
                Id = id;
                ProbeId = probeId;
                From = from;
                Until = until;
                ToleranceMinutes = toleranceMinutes;
            }
        }

        public readonly struct Reading
        {
            public readonly string ProbeId;
            public readonly long Minute;

            public Reading(string probeId, long minute)
            {
                ProbeId = probeId;
                Minute = minute;
            }
        }

        public readonly struct Gap
        {
            public readonly string BatchId;
            public readonly long From, Until, ExcessMinutes;
            public long Minutes => Until - From;
            public bool Exceeded => ExcessMinutes > 0;

            internal Gap(Batch batch, long from, long until)
            {
                BatchId = batch.Id;
                From = from;
                Until = until;
                ExcessMinutes = Math.Max(0L, until - from - batch.ToleranceMinutes);
            }
        }

        // Continuous simulation minutes. A failed equipment check leaves both operation fields null.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Gap> Gaps) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, IReadOnlyList<Reading> readings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            if (batches == null || batches.Count == 0 || readings == null)
                return (fit.Status, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var probes = new Dictionary<string, List<long>>(StringComparer.Ordinal);
            foreach (var batch in batches)
            {
                if (!ValidId(batch.Id) || !ids.Add(batch.Id) || !ValidId(batch.ProbeId) ||
                    batch.From < 0 || batch.Until <= batch.From || batch.ToleranceMinutes < 0)
                    return (fit.Status, Outcome.InvalidData, null);

                if (!probes.ContainsKey(batch.ProbeId))
                    probes.Add(batch.ProbeId, new List<long>());
            }

            long previous = 0;
            foreach (var reading in readings)
            {
                if (!ValidId(reading.ProbeId) || reading.Minute < previous)
                    return (fit.Status, Outcome.InvalidData, null);
                previous = reading.Minute;
                if (probes.TryGetValue(reading.ProbeId, out var times))
                    times.Add(reading.Minute);
            }

            var gaps = new List<Gap>(batches.Count);
            var status = Outcome.Feasible;
            foreach (var batch in batches)
            {
                var gap = Longest(batch, probes[batch.ProbeId]);
                gaps.Add(gap);
                if (gap.Exceeded)
                    status = Outcome.Infeasible;
            }
            gaps.Sort((a, b) => string.CompareOrdinal(a.BatchId, b.BatchId));
            return (fit.Status, status, gaps.AsReadOnly());
        }

        private static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static Gap Longest(Batch batch, List<long> times)
        {
            long cursor = batch.From;
            var best = new Gap(batch, cursor, cursor);
            int i = times.BinarySearch(cursor);
            if (i < 0)
                i = ~i;

            // Equal timestamps at the start are immaterial. Strict improvement keeps the first tie.
            for (; i < times.Count && times[i] < batch.Until; i++)
            {
                if (times[i] - cursor > best.Minutes)
                    best = new Gap(batch, cursor, times[i]);
                cursor = times[i];
            }
            return batch.Until - cursor > best.Minutes ? new Gap(batch, cursor, batch.Until) : best;
        }
    }
}
