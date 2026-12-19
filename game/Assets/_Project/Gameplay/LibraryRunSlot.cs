using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryRunSlot
    {
        public enum Outcome
        {
            InvalidData,
            NoSlot,
            Scheduled
        }

        // Continuous simulation minutes, half-open interval [From, To).
        public readonly struct Window
        {
            public readonly string Id;
            public readonly long From;
            public readonly long To;

            public Window(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public readonly struct Slot
        {
            public readonly string WindowId;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly long WaitMinutes;

            public Slot(string windowId, long startMinute, long endMinute, long waitMinutes)
            {
                WindowId = windowId;
                StartMinute = startMinute;
                EndMinute = endMinute;
                WaitMinutes = waitMinutes;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Cargo;
            public readonly IReadOnlyList<CargoFit.Feature> Missing;
            public readonly Outcome? Status;
            public readonly Slot? Booking;
            public readonly string Reason;

            internal Result(
                CargoFit.Verdict cargo,
                IReadOnlyList<CargoFit.Feature> missing,
                Outcome? status = null,
                Slot? booking = null,
                string reason = null)
            {
                Cargo = cargo;
                Missing = missing;
                Status = status;
                Booking = booking;
                Reason = reason;
            }
        }

        // All times are continuous simulation minutes from one epoch, [From, To).
        // Adjacent or overlapping opening windows stay continuously open.
        // Ties between windows covering the chosen start minute are broken by ordinal Id.
        // Finishing exactly at the start of a busy block or at the end of a window is allowed.
        // IDs must be trimmed, non-empty, without control characters, and unique across both lists.
        public static Result Find(
            CargoFit.Feature? declared,
            long arrivalMinute,
            long unloadMinutes,
            IReadOnlyList<Window> openingHours,
            IReadOnlyList<Window> busyIntervals)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing);

            if (arrivalMinute < 0)
                return Invalid(fit, "arrivalMinute must be non-negative.");
            if (unloadMinutes <= 0)
                return Invalid(fit, "unloadMinutes must be positive.");
            if (unloadMinutes > long.MaxValue - arrivalMinute)
                return Invalid(fit, "arrivalMinute + unloadMinutes overflows Int64.");

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            if (!TrySortAndValidate(openingHours, seenIds, "openingHours", out var sortedOpen, out string openError))
                return Invalid(fit, openError);
            if (!TrySortAndValidate(busyIntervals, seenIds, "busyIntervals", out var sortedBusy, out string busyError))
                return Invalid(fit, busyError);

            if (sortedOpen.Count == 0)
                return new Result(fit.Status, fit.Missing, Outcome.NoSlot, null, "No opening hours provided.");

            var mergedOpen = Merge(sortedOpen);
            var mergedBusy = Merge(sortedBusy);

            int busyIndex = 0;
            foreach (var span in mergedOpen)
            {
                long start = Math.Max(arrivalMinute, span.From);
                if (start >= span.To)
                    continue;

                // Keep a busy block spanning closing time for the next opening span.
                while (busyIndex < mergedBusy.Count && mergedBusy[busyIndex].From < span.To)
                {
                    var block = mergedBusy[busyIndex];
                    if (block.To <= start)
                    {
                        busyIndex++;
                        continue;
                    }

                    // Subtraction of non-negative Int64 values cannot overflow.
                    if (block.From > start && block.From - start >= unloadMinutes)
                        return Scheduled(fit, sortedOpen, start, unloadMinutes, arrivalMinute);

                    start = Math.Max(start, block.To);
                    if (start >= span.To)
                        break;

                    busyIndex++;
                }

                if (start < span.To && span.To - start >= unloadMinutes)
                    return Scheduled(fit, sortedOpen, start, unloadMinutes, arrivalMinute);
            }

            return new Result(fit.Status, fit.Missing, Outcome.NoSlot, null, "No uninterrupted unloading slot fits.");
        }

        private static Result Invalid((CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing) fit, string reason)
            => new Result(fit.Status, fit.Missing, Outcome.InvalidData, null, reason);

        private static Result Scheduled(
            (CargoFit.Verdict Status, IReadOnlyList<CargoFit.Feature> Missing) fit,
            List<Window> sortedOpen,
            long start,
            long unloadMinutes,
            long arrivalMinute)
        {
            string windowId = PickWindowId(sortedOpen, start);
            long end = checked(start + unloadMinutes);
            long wait = checked(start - arrivalMinute);
            return new Result(fit.Status, fit.Missing, Outcome.Scheduled, new Slot(windowId, start, end, wait));
        }

        private static string PickWindowId(List<Window> sortedOpen, long start)
        {
            for (int i = 0; i < sortedOpen.Count; i++)
            {
                var window = sortedOpen[i];
                if (window.From <= start && start < window.To)
                    return window.Id;
            }
            throw new InvalidOperationException("No opening window covers the selected start minute.");
        }

        private static bool TrySortAndValidate(
            IReadOnlyList<Window> source,
            HashSet<string> seenIds,
            string label,
            out List<Window> sorted,
            out string error)
        {
            sorted = null;
            error = null;
            if (source == null)
            {
                error = label + " must not be null.";
                return false;
            }

            sorted = new List<Window>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                var w = source[i];
                if (!IsValidId(w.Id))
                {
                    error = label + " contains an invalid identifier.";
                    return false;
                }
                if (!seenIds.Add(w.Id))
                {
                    error = label + " contains a duplicate identifier: " + w.Id;
                    return false;
                }
                if (w.From < 0 || w.To <= w.From)
                {
                    error = label + " contains an invalid range for identifier: " + w.Id;
                    return false;
                }
                sorted.Add(w);
            }

            sorted.Sort((a, b) =>
            {
                int cmp = a.From.CompareTo(b.From);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
            });
            return true;
        }

        private static List<Window> Merge(List<Window> sorted)
        {
            var merged = new List<Window>(sorted.Count);
            for (int i = 0; i < sorted.Count; i++)
            {
                var current = sorted[i];
                int last = merged.Count - 1;
                if (last < 0 || current.From > merged[last].To)
                    merged.Add(current);
                else if (current.To > merged[last].To)
                    merged[last] = new Window(merged[last].Id, merged[last].From, current.To);
            }
            return merged;
        }

        private static bool IsValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Trim() != id)
                return false;
            for (int i = 0; i < id.Length; i++)
                if (char.IsControl(id[i]))
                    return false;
            return true;
        }
    }
}
