using System;

namespace Game.Gameplay
{
    // Absolute simulation minutes, including windows spanning midnight.
    public static class WindowRackDetour
    {
        public readonly struct Site
        {
            public readonly string Id;
            public readonly long Open, Close, Service, FromBase, ToBase;

            public Site(string id, long open, long close, long service, long fromBase, long toBase)
            {
                Id = id;
                Open = open;
                Close = close;
                Service = service;
                FromBase = fromBase;
                ToBase = toBase;
            }

            internal void Validate()
            {
                if (string.IsNullOrWhiteSpace(Id))
                    throw new ArgumentException("Missing site ID.", nameof(Id));
                if (Open < 0 || Close <= Open || Service < 0 || FromBase < 0 || ToBase < 0)
                    throw new ArgumentOutOfRangeException(nameof(Site), Id);
            }
        }

        public readonly struct Visit
        {
            public readonly string Id;
            public readonly long Arrival, Start, Finish, LateMinutes;
            public long WaitMinutes => Start - Arrival;

            internal Visit(Site site, long arrival)
            {
                Id = site.Id;
                Arrival = arrival;
                Start = Math.Max(arrival, site.Open);
                Finish = checked(Start + site.Service);
                // Service occupies [Start, Finish). Finishing at Close is on time.
                LateMinutes = Math.Max(0, Finish - site.Close);
            }
        }

        public sealed class Schedule
        {
            public readonly long Departure, Return, LateMinutes;
            public readonly Visit First, Second;

            internal Schedule(long departure, Site first, Site second, long between)
            {
                checked
                {
                    Departure = departure;
                    First = new Visit(first, departure + first.FromBase);
                    Second = new Visit(second, First.Finish + between);
                    Return = Second.Finish + second.ToBase;
                    LateMinutes = First.LateMinutes + Second.LateMinutes;
                }
            }
        }

        // Invalid data and arithmetic overflow throw. Only cargo rejection yields null schedules.
        public static (CargoFit.Verdict Status, Schedule AB, Schedule BA, Schedule Preferred) Compare(
            CargoFit.Feature? declared, long departure, Site a, Site b, long aToB, long bToA)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null, null, null);

            a.Validate();
            b.Validate();
            int idOrder = string.CompareOrdinal(a.Id, b.Id);
            if (idOrder == 0)
                throw new ArgumentException("Duplicate site ID.", nameof(b));
            if (departure < 0) throw new ArgumentOutOfRangeException(nameof(departure));
            if (aToB < 0) throw new ArgumentOutOfRangeException(nameof(aToB));
            if (bToA < 0) throw new ArgumentOutOfRangeException(nameof(bToA));

            var ab = new Schedule(departure, a, b, aToB);
            var ba = new Schedule(departure, b, a, bToA);
            int order = ab.LateMinutes.CompareTo(ba.LateMinutes);
            if (order == 0) order = ab.Return.CompareTo(ba.Return);
            if (order == 0) order = idOrder;
            return (status, ab, ba, order < 0 ? ab : ba);
        }
    }
}
