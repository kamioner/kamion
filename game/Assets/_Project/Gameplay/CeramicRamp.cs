using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicRamp
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSlot, Found }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Reservation(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        // All intervals are half-open, in simulation minutes from the same origin.
        // Start includes preparation. Waiting is measured from arrival, even before opening.
        public static (Status Status, long? StartMinute, long? WaitMinutes) Find(
            CargoFit.Feature? declared, long arrivalMinute, long openMinute, long closeMinute,
            long preparationMinutes, long unloadingMinutes, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null, null);

            if (arrivalMinute < 0 || openMinute < 0 || closeMinute <= openMinute ||
                preparationMinutes < 0 || unloadingMinutes <= 0 ||
                preparationMinutes > long.MaxValue - unloadingMinutes || reservations == null)
                return (Status.InvalidData, null, null);

            long duration = preparationMinutes + unloadingMinutes;
            long candidate = Math.Max(arrivalMinute, openMinute);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var busy = new List<Reservation>();
            foreach (var item in reservations)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.StartMinute < 0 || item.EndMinute <= item.StartMinute)
                    return (Status.InvalidData, null, null);

                if (item.EndMinute > candidate && item.StartMinute < closeMinute)
                    busy.Add(item);
            }

            busy.Sort((a, b) =>
            {
                int order = a.StartMinute.CompareTo(b.StartMinute);
                if (order == 0) order = a.EndMinute.CompareTo(b.EndMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Merge overlapping blocks in the scan. Compare gap lengths to avoid end-time overflow.
            foreach (var item in busy)
            {
                if (item.StartMinute - candidate >= duration)
                    return (Status.Found, candidate, candidate - arrivalMinute);
                candidate = Math.Max(candidate, item.EndMinute);
            }

            if (closeMinute - candidate < duration) return (Status.NoSlot, null, null);
            return (Status.Found, candidate, candidate - arrivalMinute);
        }
    }
}
