using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourEscort
    {
        public readonly struct Shift
        {
            public readonly string PersonId;
            public readonly long FromMinute, ToMinute;

            public Shift(string personId, long fromMinute, long toMinute)
            {
                PersonId = personId;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public readonly struct Slot
        {
            public readonly string DriverId, CuratorId;
            public readonly long StartMinute, EndMinute, WaitMinutes;

            internal Slot(string driverId, string curatorId, long start, long end, long arrival)
            {
                DriverId = driverId;
                CuratorId = curatorId;
                StartMinute = start;
                EndMinute = end;
                WaitMinutes = start - arrival;
            }
        }

        public enum Outcome { InvalidInput, NoSlot, Scheduled }

        // A blocked cargo declaration leaves both operation fields empty.
        public static (CargoFit.Verdict Fit, Outcome? Status, Slot? Booking) Find(
            CargoFit.Feature? declared, long arrivalMinute, long durationMinutes,
            IReadOnlyList<Shift> drivers, IReadOnlyList<Shift> curators)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (arrivalMinute < 0 || durationMinutes <= 0 ||
                arrivalMinute > long.MaxValue - durationMinutes ||
                !Valid(drivers) || !Valid(curators))
                return (fit, Outcome.InvalidInput, null);

            Slot? best = null;
            foreach (var driver in drivers)
            foreach (var curator in curators)
            {
                long start = Math.Max(arrivalMinute, Math.Max(driver.FromMinute, curator.FromMinute));
                long limit = Math.Min(driver.ToMinute, curator.ToMinute);
                // Subtract before adding. Ending at the exclusive boundary is legal.
                if (limit - start < durationMinutes)
                    continue;

                if (!best.HasValue || Earlier(start, driver.PersonId, curator.PersonId, best.Value))
                    best = new Slot(driver.PersonId, curator.PersonId, start,
                        start + durationMinutes, arrivalMinute);
            }

            return (fit, best.HasValue ? Outcome.Scheduled : Outcome.NoSlot, best);
        }

        private static bool Earlier(long start, string driver, string curator, Slot best)
        {
            if (start != best.StartMinute)
                return start < best.StartMinute;

            int order = string.CompareOrdinal(driver, best.DriverId);
            return order < 0 || (order == 0 && string.CompareOrdinal(curator, best.CuratorId) < 0);
        }

        // A person may have multiple shifts. Each definition is unique within its role.
        private static bool Valid(IReadOnlyList<Shift> shifts)
        {
            if (shifts == null)
                return false;

            var seen = new HashSet<(string, long, long)>();
            foreach (var shift in shifts)
            {
                if (string.IsNullOrWhiteSpace(shift.PersonId) || shift.FromMinute < 0 ||
                    shift.ToMinute <= shift.FromMinute ||
                    !seen.Add((shift.PersonId, shift.FromMinute, shift.ToMinute)))
                    return false;
            }
            return true;
        }
    }
}
