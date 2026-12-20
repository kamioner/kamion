using System;

namespace Game.Gameplay
{
    public static class PickupDetour
    {
        public enum Status { Unknown, Incompatible, Invalid, Overflow, Compatible }

        public readonly struct Leg
        {
            public readonly long? Metres;
            public readonly long? Minutes;

            public Leg(long? metres, long? minutes)
            {
                Metres = metres;
                Minutes = minutes;
            }

            internal bool Invalid => Metres < 0 || Minutes < 0;
            internal bool Missing => !Metres.HasValue || !Minutes.HasValue;
        }

        public readonly struct Comparison
        {
            public readonly long DirectArrival, DetourArrival, WaitMinutes;
            public readonly long DeltaMetres, DeltaMinutes, SlackMinutes;
            public bool OnTime => SlackMinutes > 0;

            internal Comparison(long direct, long detour, long wait, long deltaMetres, long deadline)
            {
                DirectArrival = direct;
                DetourArrival = detour;
                WaitMinutes = wait;
                DeltaMetres = deltaMetres;
                DeltaMinutes = detour - direct;
                SlackMinutes = deadline - detour;
            }
        }

        // All timestamps use the same simulation epoch. The deadline is exclusive.
        public static (Status State, Comparison? Result) Compare(
            CargoFit.Feature? declared, long? departure, long? readyAt, long? deadline,
            Leg direct, Leg toWarehouse, Leg fromWarehouse, long? loadingMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (departure < 0 || readyAt < 0 || deadline <= departure || deadline < 0 ||
                loadingMinutes < 0 || direct.Invalid || toWarehouse.Invalid || fromWarehouse.Invalid)
                return (Status.Invalid, null);
            if (!departure.HasValue || !readyAt.HasValue || !deadline.HasValue ||
                !loadingMinutes.HasValue || direct.Missing || toWarehouse.Missing || fromWarehouse.Missing)
                return (Status.Unknown, null);

            try
            {
                checked
                {
                    long directArrival = departure.Value + direct.Minutes.Value;
                    long warehouse = departure.Value + toWarehouse.Minutes.Value;
                    long pickup = Math.Max(warehouse, readyAt.Value);
                    long arrival = pickup + loadingMinutes.Value + fromWarehouse.Minutes.Value;
                    long metres = toWarehouse.Metres.Value + fromWarehouse.Metres.Value;
                    return (Status.Compatible, new Comparison(directArrival, arrival,
                        pickup - warehouse, metres - direct.Metres.Value, deadline.Value));
                }
            }
            catch (OverflowException)
            {
                return (Status.Overflow, null);
            }
        }
    }
}
