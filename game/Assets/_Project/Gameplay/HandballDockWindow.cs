using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Selects the earliest feasible unloading dock gap within each dock's working hours
    /// after subtracting existing reservations. Uses continuous integer simulation minutes
    /// and half-open intervals [from, to); touching a reservation or closing minute is allowed.
    /// </summary>
    public static class HandballDockWindow
    {
        public enum Status
        {
            InvalidData,
            Infeasible,
            Scheduled
        }

        public readonly struct Dock
        {
            public readonly string Id;
            public readonly long OpenMinute;
            public readonly long CloseMinute;

            public Dock(string id, long openMinute, long closeMinute)
            {
                Id = id;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
            }
        }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly string DockId;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Reservation(string id, string dockId, long startMinute, long endMinute)
            {
                Id = id;
                DockId = dockId;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public readonly struct Slot : IEquatable<Slot>
        {
            public readonly string DockId;
            public readonly long StartMinute;
            public readonly long EndMinute;
            public readonly long WaitMinutes;

            internal Slot(string dockId, long startMinute, long endMinute, long waitMinutes)
            {
                DockId = dockId;
                StartMinute = startMinute;
                EndMinute = endMinute;
                WaitMinutes = waitMinutes;
            }

            public bool Equals(Slot other) =>
                string.Equals(DockId, other.DockId, StringComparison.Ordinal) &&
                StartMinute == other.StartMinute &&
                EndMinute == other.EndMinute &&
                WaitMinutes == other.WaitMinutes;

            public override bool Equals(object obj) => obj is Slot other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (DockId == null ? 0 : StringComparer.Ordinal.GetHashCode(DockId));
                    hash = hash * 31 + StartMinute.GetHashCode();
                    hash = hash * 31 + EndMinute.GetHashCode();
                    hash = hash * 31 + WaitMinutes.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Slot({DockId}, [{StartMinute}, {EndMinute}), wait={WaitMinutes})";
        }

        public readonly struct Result : IEquatable<Result>
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Status? State;
            public readonly Slot? Best;

            public bool HasResult =>
                Verdict == CargoFit.Verdict.Compatible &&
                State == Status.Scheduled &&
                Best.HasValue;

            internal Result(CargoFit.Verdict verdict, Status? state, Slot? best)
            {
                Verdict = verdict;
                State = state;
                Best = best;
            }

            public bool Equals(Result other) =>
                Verdict == other.Verdict &&
                State == other.State &&
                Nullable.Equals(Best, other.Best);

            public override bool Equals(object obj) => obj is Result other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + Verdict.GetHashCode();
                    hash = hash * 31 + State.GetHashCode();
                    hash = hash * 31 + Best.GetHashCode();
                    return hash;
                }
            }

            public override string ToString() =>
                $"Result({Verdict}, {State?.ToString() ?? "null"}, {Best?.ToString() ?? "null"})";
        }

        private readonly struct IndexedReservation
        {
            public readonly int Index;
            public readonly Reservation Booking;

            public IndexedReservation(int index, Reservation booking)
            {
                Index = index;
                Booking = booking;
            }
        }

        /// <summary>
        /// Checks pallet compatibility first via <see cref="CargoFit.Check"/>.
        /// For Unknown or Incompatible verdicts returns immediately with no state and no result.
        /// Picks the dock with the shortest wait (ties broken by ordinal dock ID).
        /// Does not mutate input collections.
        /// </summary>
        public static Result Find(
            CargoFit.Feature? declared,
            long arrivalMinute,
            long serviceMinutes,
            IReadOnlyList<Dock> docks,
            IReadOnlyList<Reservation> reservations)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, null, null);

            if (arrivalMinute < 0 ||
                serviceMinutes <= 0 ||
                serviceMinutes > long.MaxValue - arrivalMinute ||
                docks == null ||
                reservations == null)
            {
                return new Result(verdict, Status.InvalidData, null);
            }

            var dockWindows = new Dictionary<string, Dock>(StringComparer.Ordinal);
            var calendars = new Dictionary<string, List<IndexedReservation>>(StringComparer.Ordinal);
            for (int i = 0; i < docks.Count; i++)
            {
                Dock dock = docks[i];
                if (!IsValidId(dock.Id) ||
                    dock.OpenMinute < 0 ||
                    dock.CloseMinute <= dock.OpenMinute ||
                    dockWindows.ContainsKey(dock.Id))
                {
                    return new Result(verdict, Status.InvalidData, null);
                }

                dockWindows.Add(dock.Id, dock);
                calendars.Add(dock.Id, new List<IndexedReservation>());
            }

            var reservationIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                Reservation booking = reservations[i];
                if (!IsValidId(booking.Id) ||
                    !reservationIds.Add(booking.Id) ||
                    !IsValidId(booking.DockId) ||
                    booking.StartMinute < 0 ||
                    booking.EndMinute <= booking.StartMinute ||
                    !calendars.TryGetValue(booking.DockId, out var calendar))
                {
                    return new Result(verdict, Status.InvalidData, null);
                }

                calendar.Add(new IndexedReservation(i, booking));
            }

            Slot? best = null;
            for (int i = 0; i < docks.Count; i++)
            {
                Dock dock = docks[i];
                var calendar = calendars[dock.Id];
                // Preserve original event order when two reservations share the same start minute.
                calendar.Sort((a, b) => a.Booking.StartMinute != b.Booking.StartMinute
                    ? a.Booking.StartMinute.CompareTo(b.Booking.StartMinute)
                    : a.Index.CompareTo(b.Index));

                long candidateStart = Math.Max(arrivalMinute, dock.OpenMinute);
                for (int j = 0; j < calendar.Count; j++)
                {
                    Reservation booking = calendar[j].Booking;
                    if (booking.EndMinute <= candidateStart)
                        continue;

                    // Compare gap length by subtraction to avoid overflow near long.MaxValue.
                    // Equality means service finishes exactly when the reservation starts (allowed).
                    if (booking.StartMinute - candidateStart >= serviceMinutes)
                        break;

                    candidateStart = booking.EndMinute;
                }

                // Both CloseMinute and candidateStart are >= 0, so subtraction cannot overflow.
                if (dock.CloseMinute - candidateStart < serviceMinutes)
                    continue;

                long endMinute = checked(candidateStart + serviceMinutes);
                long waitMinutes = candidateStart - arrivalMinute;

                if (!best.HasValue ||
                    waitMinutes < best.Value.WaitMinutes ||
                    (waitMinutes == best.Value.WaitMinutes &&
                     string.CompareOrdinal(dock.Id, best.Value.DockId) < 0))
                {
                    best = new Slot(dock.Id, candidateStart, endMinute, waitMinutes);
                }
            }

            return new Result(verdict, best.HasValue ? Status.Scheduled : Status.Infeasible, best);
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);
    }
}
