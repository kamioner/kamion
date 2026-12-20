using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightBay
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoSlot, Available }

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

        public readonly struct Result
        {
            public readonly Status Status;
            // Only Available carries a service interval.
            public readonly long? StartMinute;
            public readonly long? EndMinute;

            internal Result(Status status, long? start = null, long? end = null)
            {
                Status = status;
                StartMinute = start;
                EndMinute = end;
            }
        }

        // All intervals are half-open, in simulation minutes from the same origin.
        public static Result FindEarliest(CargoFit.Feature? declared, long openMinute,
            long closeMinute, long arrivalMinute, long serviceMinutes,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Status.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Status.Unknown);

            if (openMinute < 0 || closeMinute <= openMinute || arrivalMinute < 0 ||
                serviceMinutes <= 0 || reservations == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var busy = new List<Reservation>();
            foreach (var item in reservations)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.StartMinute < 0 || item.EndMinute <= item.StartMinute)
                    return new Result(Status.InvalidData);

                long start = Math.Max(openMinute, item.StartMinute);
                long end = Math.Min(closeMinute, item.EndMinute);
                if (start < end)
                    busy.Add(new Reservation(item.Id, start, end));
            }

            busy.Sort((a, b) =>
            {
                int order = a.StartMinute.CompareTo(b.StartMinute);
                return order != 0 ? order : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });

            // Merge as we scan. Compare the gap before adding to avoid overflow.
            long cursor = Math.Max(openMinute, arrivalMinute);
            foreach (var item in busy)
            {
                if (item.StartMinute - cursor >= serviceMinutes)
                    return new Result(Status.Available, cursor, cursor + serviceMinutes);
                cursor = Math.Max(cursor, item.EndMinute);
            }

            return closeMinute - cursor >= serviceMinutes
                ? new Result(Status.Available, cursor, cursor + serviceMinutes)
                : new Result(Status.NoSlot);
        }
    }
}
