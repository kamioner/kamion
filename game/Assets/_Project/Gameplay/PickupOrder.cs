using System;

namespace Game.Gameplay
{
    public static class PickupOrder
    {
        public enum Status { Unknown, Incompatible, Incomplete, Invalid, Overflow, Compared }

        // All times are simulation minutes from one epoch. Null means missing.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long? Ready, Service, FromStart, ToGoal;

            public Stop(string id, long? ready, long? service, long? fromStart, long? toGoal)
            {
                Id = id;
                Ready = ready;
                Service = service;
                FromStart = fromStart;
                ToGoal = toGoal;
            }

            internal bool Invalid => string.IsNullOrWhiteSpace(Id) ||
                Ready < 0 || Service < 0 || FromStart < 0 || ToGoal < 0;

            internal bool Complete => Ready.HasValue && Service.HasValue &&
                FromStart.HasValue && ToGoal.HasValue;

            // Service occupies [max(arrival, ready), departure).
            internal long Departure(long arrival) =>
                checked(Math.Max(arrival, Ready.Value) + Service.Value);
        }

        public static (Status State, string FirstId, long? ArrivalAB, long? ArrivalBA) Compare(
            CargoFit.Feature? declared, long? start, Stop a, Stop b, long? ab, long? ba)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Status.Unknown, null, null, null);

            int order = string.CompareOrdinal(a.Id, b.Id);
            if (a.Invalid || b.Invalid || order == 0 || start < 0 || ab < 0 || ba < 0)
                return (Status.Invalid, null, null, null);
            if (!a.Complete || !b.Complete || !start.HasValue || !ab.HasValue || !ba.HasValue)
                return (Status.Incomplete, null, null, null);

            try
            {
                long arrivalAB = Arrival(start.Value, a, b, ab.Value);
                long arrivalBA = Arrival(start.Value, b, a, ba.Value);
                bool aFirst = arrivalAB < arrivalBA || (arrivalAB == arrivalBA && order < 0);
                return (Status.Compared, aFirst ? a.Id : b.Id, arrivalAB, arrivalBA);
            }
            catch (OverflowException)
            {
                return (Status.Overflow, null, null, null);
            }
        }

        static long Arrival(long start, Stop first, Stop second, long between)
        {
            checked
            {
                long departure = first.Departure(start + first.FromStart.Value);
                return second.Departure(departure + between) + second.ToGoal.Value;
            }
        }
    }
}
