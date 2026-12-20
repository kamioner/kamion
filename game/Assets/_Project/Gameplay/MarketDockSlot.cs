using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MarketDockSlot
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Assigned
        }

        // Half-open interval [StartMinute, EndMinute) in continuous simulation minutes, without daily wrap.
        public readonly struct Window : IEquatable<Window>
        {
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Window(long startMinute, long endMinute)
            {
                StartMinute = startMinute;
                EndMinute = endMinute;
            }

            internal bool IsValid => StartMinute >= 0 && EndMinute > StartMinute;

            public bool Equals(Window other)
            {
                return StartMinute == other.StartMinute && EndMinute == other.EndMinute;
            }

            public override bool Equals(object obj)
            {
                return obj is Window other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return (StartMinute.GetHashCode() * 397) ^ EndMinute.GetHashCode();
                }
            }

            public static bool operator ==(Window left, Window right) => left.Equals(right);
            public static bool operator !=(Window left, Window right) => !left.Equals(right);

            public override string ToString() => $"[{StartMinute}, {EndMinute})";
        }

        public sealed class Dock
        {
            public string Id { get; }
            public IReadOnlyList<Window> OperatingHours { get; }

            public Dock(string id, IReadOnlyList<Window> operatingHours)
            {
                Id = id;
                OperatingHours = operatingHours;
            }
        }

        public sealed class Reservation
        {
            public string Id { get; }
            public string DockId { get; }
            public Window Window { get; }

            public Reservation(string id, string dockId, Window window)
            {
                Id = id;
                DockId = dockId;
                Window = window;
            }
        }

        public sealed class Assignment
        {
            public string DockId { get; }
            public long StartMinute { get; }
            public long EndMinute { get; }
            public long WaitMinutes { get; }
            public Window Slot => new Window(StartMinute, EndMinute);

            internal Assignment(string dockId, long startMinute, long endMinute, long waitMinutes)
            {
                DockId = dockId;
                StartMinute = startMinute;
                EndMinute = endMinute;
                WaitMinutes = waitMinutes;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict FitStatus { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string Error { get; }
            public Assignment Chosen { get; }

            internal Result(
                CargoFit.Verdict fitStatus,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string error,
                Assignment chosen)
            {
                FitStatus = fitStatus;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Error = error;
                Chosen = chosen;
            }
        }

        private readonly struct IndexedWindow
        {
            public readonly int Index;
            public readonly Window Window;

            public IndexedWindow(int index, Window window)
            {
                Index = index;
                Window = window;
            }
        }

        // Finds the earliest continuous free gap [StartMinute, StartMinute + serviceMinutes)
        // within each dock's operating hours after subtracting reservations.
        // CargoFit.Check(CargoFit.Feature.Pallets, declared) runs before any input validation;
        // Unknown and Incompatible return FitBlocked with Chosen = null.
        // Touching a reservation boundary (slot end == reservation start, or reservation end == slot start) is allowed.
        // Ties in wait time (earliest start) are broken by dock ID using Ordinal comparison.
        public static Result Find(
            CargoFit.Feature? declared,
            long arrivalMinute,
            long serviceMinutes,
            IReadOnlyList<Dock> docks,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (arrivalMinute < 0)
                return Invalid($"Arrival minute must be non-negative (got {arrivalMinute}).");
            if (serviceMinutes <= 0)
                return Invalid($"Service duration must be positive (got {serviceMinutes}).");
            if (serviceMinutes > long.MaxValue - arrivalMinute)
                return Invalid("Arrival minute plus service duration overflows Int64.");
            if (docks == null)
                return Invalid("Docks collection is null.");
            if (reservations == null)
                return Invalid("Reservations collection is null.");

            var dockIds = new HashSet<string>(StringComparer.Ordinal);
            var dockReservations = new Dictionary<string, List<IndexedWindow>>(StringComparer.Ordinal);

            for (int i = 0; i < docks.Count; i++)
            {
                var dock = docks[i];
                if (dock == null)
                    return Invalid($"Dock at index {i} is null.");
                if (!IsValidId(dock.Id))
                    return Invalid($"Dock at index {i} has an invalid ID.");
                if (!dockIds.Add(dock.Id))
                    return Invalid($"Duplicate dock ID '{dock.Id}'.");
                if (dock.OperatingHours == null)
                    return Invalid($"Dock '{dock.Id}' has null operating hours.");

                for (int j = 0; j < dock.OperatingHours.Count; j++)
                {
                    if (!dock.OperatingHours[j].IsValid)
                        return Invalid($"Dock '{dock.Id}' has invalid operating window at index {j}: {dock.OperatingHours[j]}.");
                }

                dockReservations.Add(dock.Id, new List<IndexedWindow>());
            }

            var reservationIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                var reservation = reservations[i];
                if (reservation == null)
                    return Invalid($"Reservation at index {i} is null.");
                if (!IsValidId(reservation.Id))
                    return Invalid($"Reservation at index {i} has an invalid ID.");
                if (!reservationIds.Add(reservation.Id))
                    return Invalid($"Duplicate reservation ID '{reservation.Id}'.");
                if (!IsValidId(reservation.DockId) || !dockReservations.TryGetValue(reservation.DockId, out var list))
                    return Invalid($"Reservation '{reservation.Id}' references unknown dock ID '{reservation.DockId}'.");
                if (!reservation.Window.IsValid)
                    return Invalid($"Reservation '{reservation.Id}' has invalid window: {reservation.Window}.");

                list.Add(new IndexedWindow(i, reservation.Window));
            }

            string bestDockId = null;
            long bestStart = 0;
            bool found = false;

            for (int i = 0; i < docks.Count; i++)
            {
                var dock = docks[i];
                if (dock.OperatingHours.Count == 0)
                    continue;

                var openWindows = MergeWindows(dock.OperatingHours);
                var busyWindows = MergeWindows(dockReservations[dock.Id]);

                long? start = FindEarliestStart(openWindows, busyWindows, arrivalMinute, serviceMinutes);
                if (!start.HasValue)
                    continue;

                if (!found ||
                    start.Value < bestStart ||
                    (start.Value == bestStart && string.CompareOrdinal(dock.Id, bestDockId) < 0))
                {
                    found = true;
                    bestDockId = dock.Id;
                    bestStart = start.Value;
                }
            }

            if (!found)
                return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), Outcome.Infeasible, null, null);

            long endMinute = checked(bestStart + serviceMinutes);
            long waitMinutes = checked(bestStart - arrivalMinute);
            return new Result(
                fit.Status,
                Array.Empty<CargoFit.Feature>(),
                Outcome.Assigned,
                null,
                new Assignment(bestDockId, bestStart, endMinute, waitMinutes));
        }

        private static long? FindEarliestStart(
            List<Window> openWindows,
            List<Window> busyWindows,
            long arrivalMinute,
            long serviceMinutes)
        {
            int busyIndex = 0;
            for (int i = 0; i < openWindows.Count; i++)
            {
                var open = openWindows[i];
                long start = arrivalMinute > open.StartMinute ? arrivalMinute : open.StartMinute;

                while (open.EndMinute - start >= serviceMinutes)
                {
                    while (busyIndex < busyWindows.Count && busyWindows[busyIndex].EndMinute <= start)
                        busyIndex++;

                    // Touching the start of a reservation (busy.StartMinute - start == serviceMinutes) is permitted.
                    if (busyIndex == busyWindows.Count || busyWindows[busyIndex].StartMinute - start >= serviceMinutes)
                        return start;

                    // Keep a reservation that spans beyond closing time active for subsequent operating windows.
                    if (busyWindows[busyIndex].EndMinute >= open.EndMinute)
                        break;

                    start = busyWindows[busyIndex].EndMinute;
                    busyIndex++;
                }
            }

            return null;
        }

        private static List<Window> MergeWindows(IReadOnlyList<Window> source)
        {
            var indexed = new List<IndexedWindow>(source.Count);
            for (int i = 0; i < source.Count; i++)
                indexed.Add(new IndexedWindow(i, source[i]));

            return MergeWindows(indexed);
        }

        private static List<Window> MergeWindows(List<IndexedWindow> source)
        {
            if (source.Count == 0)
                return new List<Window>(0);

            var sorted = new List<IndexedWindow>(source);
            sorted.Sort((a, b) =>
            {
                int cmp = a.Window.StartMinute.CompareTo(b.Window.StartMinute);
                return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
            });

            var merged = new List<Window>(sorted.Count);
            for (int i = 0; i < sorted.Count; i++)
            {
                var current = sorted[i].Window;
                int last = merged.Count - 1;
                if (last < 0 || current.StartMinute > merged[last].EndMinute)
                {
                    merged.Add(current);
                }
                else if (current.EndMinute > merged[last].EndMinute)
                {
                    merged[last] = new Window(merged[last].StartMinute, current.EndMinute);
                }
            }

            return merged;
        }

        private static bool IsValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !string.Equals(id, id.Trim(), StringComparison.Ordinal))
                return false;

            for (int i = 0; i < id.Length; i++)
            {
                if (char.IsControl(id[i]))
                    return false;
            }

            return true;
        }

        private static Result Invalid(string error)
        {
            return new Result(
                CargoFit.Verdict.Compatible,
                Array.Empty<CargoFit.Feature>(),
                Outcome.InvalidData,
                error,
                null);
        }
    }
}
