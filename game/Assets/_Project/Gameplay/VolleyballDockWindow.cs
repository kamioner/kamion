using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9808: earliest free gap in each hall ramp's working hours after subtracting reservations.
    // Half-open intervals [from, to) in continuous simulation minutes; touching a reservation is allowed,
    // and service may finish exactly at the ramp's closing minute.
    public static class VolleyballDockWindow
    {
        public enum Outcome { InvalidData, Infeasible, Selected }

        // Working window [OpenMinute, CloseMinute) of one hall ramp.
        public sealed class Ramp
        {
            public string Id;
            public long OpenMinute, CloseMinute;
        }

        // Reservation [StartMinute, EndMinute) on a ramp; may touch a service window on both sides.
        public readonly struct Reservation
        {
            public readonly string RampId;
            public readonly long StartMinute, EndMinute;

            public Reservation(string rampId, long startMinute, long endMinute)
            {
                RampId = rampId;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        // Chosen service window [StartMinute, FinishMinute) on the best ramp.
        public readonly struct Window : IEquatable<Window>
        {
            public readonly string RampId;
            public readonly long StartMinute, FinishMinute, WaitMinutes;

            internal Window(string rampId, long startMinute, long finishMinute, long waitMinutes)
            {
                RampId = rampId;
                StartMinute = startMinute;
                FinishMinute = finishMinute;
                WaitMinutes = waitMinutes;
            }

            public bool Equals(Window other) =>
                string.Equals(RampId, other.RampId, StringComparison.Ordinal) &&
                StartMinute == other.StartMinute &&
                FinishMinute == other.FinishMinute &&
                WaitMinutes == other.WaitMinutes;

            public override bool Equals(object obj) => obj is Window other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (RampId == null ? 0 : StringComparer.Ordinal.GetHashCode(RampId));
                    hash = hash * 31 + StartMinute.GetHashCode();
                    hash = hash * 31 + FinishMinute.GetHashCode();
                    hash = hash * 31 + WaitMinutes.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Window({RampId}, [{StartMinute}, {FinishMinute}), wait {WaitMinutes})";
        }

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation; Unknown or
        /// Incompatible returns the verdict with no outcome and no selection. Invalid identifiers,
        /// references, ranges or overflow yield <see cref="Outcome.InvalidData"/>; valid data with no
        /// fitting gap yields <see cref="Outcome.Infeasible"/>. The earliest start wins, remaining ties
        /// are resolved by ordinal ramp ID. Input collections are not mutated.
        /// </summary>
        public static (CargoFit.Verdict Fit, Outcome? Status, Window? Selection) Choose(
            CargoFit.Feature? declared, long arrivalMinute, long serviceMinutes,
            IReadOnlyList<Ramp> ramps, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            if (arrivalMinute < 0 || serviceMinutes <= 0 || ramps == null || reservations == null)
                return (fit, Outcome.InvalidData, null);

            var schedules = new Dictionary<string, List<KeyValuePair<int, Reservation>>>(StringComparer.Ordinal);
            var windows = new Dictionary<string, Ramp>(StringComparer.Ordinal);
            foreach (var ramp in ramps)
            {
                if (ramp == null || !ValidId(ramp.Id) || windows.ContainsKey(ramp.Id) ||
                    ramp.OpenMinute < 0 || ramp.CloseMinute <= ramp.OpenMinute)
                    return (fit, Outcome.InvalidData, null);
                windows.Add(ramp.Id, ramp);
                schedules.Add(ramp.Id, new List<KeyValuePair<int, Reservation>>());
            }

            for (int i = 0; i < reservations.Count; i++)
            {
                Reservation block = reservations[i];
                if (block.StartMinute < 0 || block.EndMinute <= block.StartMinute ||
                    !ValidId(block.RampId) || !schedules.TryGetValue(block.RampId, out var schedule))
                    return (fit, Outcome.InvalidData, null);
                schedule.Add(new KeyValuePair<int, Reservation>(i, block));
            }

            Window? best = null;
            foreach (var pair in schedules)
            {
                Ramp ramp = windows[pair.Key];
                var blocks = pair.Value;
                // Stable by original event order for equal starts; inputs are never modified.
                blocks.Sort((a, b) => a.Value.StartMinute != b.Value.StartMinute
                    ? a.Value.StartMinute.CompareTo(b.Value.StartMinute)
                    : a.Key.CompareTo(b.Key));

                long start = Math.Max(arrivalMinute, ramp.OpenMinute);
                foreach (var entry in blocks)
                {
                    Reservation block = entry.Value;
                    if (block.EndMinute <= start) continue;
                    // Gap fits; equality means service ends exactly at the reservation start (touch allowed).
                    if (block.StartMinute - start >= serviceMinutes) break;
                    start = block.EndMinute;
                }

                // Subtraction form: CloseMinute >= 0 and start >= 0, so this never overflows.
                if (ramp.CloseMinute - start < serviceMinutes) continue;
                long finish = start + serviceMinutes; // Safe: finish <= CloseMinute <= long.MaxValue.

                if (!best.HasValue || start < best.Value.StartMinute ||
                    (start == best.Value.StartMinute && string.CompareOrdinal(pair.Key, best.Value.RampId) < 0))
                    best = new Window(pair.Key, start, finish, start - arrivalMinute);
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
