using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryIntake
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoSolution, Success }

        public readonly struct Delivery
        {
            public readonly string Id;
            public readonly int Minute;
            public readonly int Kg;

            public Delivery(string id, int minute, int kg)
            {
                Id = id;
                Minute = minute;
                Kg = kg;
            }
        }

        // FreeKg is measured before our unload. OverflowKg describes the first
        // group that cannot fit, or our own load if all groups fit.
        public readonly struct Result
        {
            public readonly Status State;
            public readonly int? FreeKg;
            public readonly long OverflowKg;
            public readonly int? OverflowMinute;

            internal Result(Status state, int? freeKg = null, long overflowKg = 0, int? overflowMinute = null)
            {
                State = state;
                FreeKg = freeKg;
                OverflowKg = overflowKg;
                OverflowMinute = overflowMinute;
            }
        }

        // Snapshot precedes events at startMinute. Consumption spans [previous, next).
        // The receiving window applies to our truck. All minutes share one epoch.
        public static Result Check(CargoFit.Feature? declared, int capacityKg, int initialKg,
            int kgPerMinute, int startMinute, int arrivalMinute, int openMinute, int closeMinute,
            int loadKg, IReadOnlyList<Delivery> scheduled)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (capacityKg <= 0 || initialKg < 0 || initialKg > capacityKg || kgPerMinute < 0 ||
                startMinute < 0 || arrivalMinute < startMinute || openMinute < 0 ||
                closeMinute <= openMinute || loadKg <= 0 || scheduled == null)
                return new Result(Status.InvalidInput);

            var events = new List<Delivery>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var delivery in scheduled)
            {
                if (string.IsNullOrWhiteSpace(delivery.Id) || !ids.Add(delivery.Id) ||
                    delivery.Minute < 0 || delivery.Kg <= 0)
                    return new Result(Status.InvalidInput);
                if (delivery.Minute >= startMinute && delivery.Minute <= arrivalMinute)
                    events.Add(delivery);
            }
            if (arrivalMinute < openMinute || arrivalMinute >= closeMinute)
                return new Result(Status.NoSolution);

            events.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute) : string.CompareOrdinal(a.Id, b.Id));

            // Both int * int and a group of at most int.MaxValue int loads fit in long.
            long stock = initialKg;
            int previous = startMinute;
            int i = 0;
            while (i < events.Count)
            {
                int minute = events[i].Minute;
                stock = Math.Max(0L, stock - (long)kgPerMinute * (minute - previous));
                previous = minute;
                do
                {
                    stock += events[i++].Kg;
                } while (i < events.Count && events[i].Minute == minute);

                if (stock > capacityKg)
                    return new Result(Status.NoSolution, null, stock - capacityKg, minute);
            }

            stock = Math.Max(0L, stock - (long)kgPerMinute * (arrivalMinute - previous));
            int free = capacityKg - (int)stock;
            return loadKg > free
                ? new Result(Status.NoSolution, free, loadKg - free, arrivalMinute)
                : new Result(Status.Success, free);
        }
    }
}
