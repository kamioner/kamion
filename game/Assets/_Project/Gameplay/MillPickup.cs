using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MillPickup
    {
        public enum Outcome { NotEvaluated, InvalidData, NoWindow, Scheduled }

        public readonly struct Booking
        {
            public readonly string RampId;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly long StopMinutes; // Waiting plus loading.

            internal Booking(string rampId, long start, long end, long arrival)
            {
                RampId = rampId;
                StartMinute = start;
                EndMinute = end;
                StopMinutes = end - arrival;
            }
        }

        // Each free window must cover the entire operation, including setup.
        public static (CargoFit.Verdict Fit, Outcome Status, Booking? Pickup) Find(
            CargoFit.Feature? declared, long arrivalMinute, long setupMinutes, long minutesPerPallet,
            IReadOnlyList<(string Id, long ReadyMinute, long Pallets)> batches,
            IReadOnlyList<(string RampId, long From, long To)> windows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null);

            if (arrivalMinute < 0 || setupMinutes < 0 || minutesPerPallet <= 0 ||
                batches == null || batches.Count == 0 || windows == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long earliest = arrivalMinute;
            long duration = setupMinutes;
            foreach (var batch in batches)
            {
                if (!ValidId(batch.Id) || !ids.Add(batch.Id) || batch.ReadyMinute < 0 ||
                    batch.Pallets <= 0 || batch.Pallets > (long.MaxValue - duration) / minutesPerPallet)
                    return (fit, Outcome.InvalidData, null);

                earliest = Math.Max(earliest, batch.ReadyMinute);
                duration += batch.Pallets * minutesPerPallet;
            }

            var seen = new HashSet<(string, long, long)>();
            Booking? best = null;
            foreach (var window in windows)
            {
                if (!ValidId(window.RampId) || window.From < 0 || window.To <= window.From ||
                    !seen.Add(window))
                    return (fit, Outcome.InvalidData, null);

                long start = Math.Max(earliest, window.From);
                // Check remaining capacity before adding, even near long.MaxValue.
                if (window.To - start < duration)
                    continue;

                if (!best.HasValue || start < best.Value.StartMinute ||
                    (start == best.Value.StartMinute &&
                     string.CompareOrdinal(window.RampId, best.Value.RampId) < 0))
                    best = new Booking(window.RampId, start, start + duration, arrivalMinute);
            }

            return (fit, best.HasValue ? Outcome.Scheduled : Outcome.NoWindow, best);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && !Array.Exists(id.ToCharArray(), char.IsControl);
    }
}
