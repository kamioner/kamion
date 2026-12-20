using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaCircuit
    {
        public readonly struct Cinema
        {
            public readonly string Id;
            public readonly long Open, Close, ServiceMinutes;

            public Cinema(string id, long open, long close, long serviceMinutes)
            {
                Id = id;
                Open = open;
                Close = close;
                ServiceMinutes = serviceMinutes;
            }

            internal bool Valid => ValidId(Id) && Open >= 0 && Close > Open && ServiceMinutes > 0;
        }

        public readonly struct Leg
        {
            public readonly string From, To;
            public readonly long Minutes;

            public Leg(string from, string to, long minutes)
            {
                From = from;
                To = to;
                Minutes = minutes;
            }
        }

        public readonly struct Visit
        {
            public readonly string Id;
            public readonly long Arrival, Start, Finish;

            internal Visit(Cinema cinema, long arrival)
            {
                Id = cinema.Id;
                Arrival = arrival;
                Start = Math.Max(arrival, cinema.Open);
                Finish = checked(Start + cinema.ServiceMinutes);
            }
        }

        public sealed class Route
        {
            public readonly Visit First, Second;
            public readonly long ReturnMinute;

            internal Route(Visit first, Visit second, long returnMinute)
            {
                First = first;
                Second = second;
                ReturnMinute = returnMinute;
            }
        }

        public enum Status { InvalidData, Infeasible, Planned }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // All times are continuous simulation minutes. A blocked cargo has no operation status.
        public static (CargoFit.Verdict Verdict, Status? Outcome, Route Plan) Choose(
            CargoFit.Feature? declared, string depot, long departure, Cinema a, Cinema b,
            IReadOnlyList<Leg> legs)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null, null);

            bool Known(string id) => id == depot || id == a.Id || id == b.Id;
            if (!ValidId(depot) || departure < 0 || !a.Valid || !b.Valid ||
                a.Id == b.Id || depot == a.Id || depot == b.Id || legs == null)
                return (verdict, Status.InvalidData, null);

            var times = new Dictionary<(string, string), long>();
            foreach (var leg in legs)
            {
                if (!Known(leg.From) || !Known(leg.To) || leg.From == leg.To ||
                    leg.Minutes < 0 || !times.TryAdd((leg.From, leg.To), leg.Minutes))
                    return (verdict, Status.InvalidData, null);
            }

            Route Evaluate(Cinema first, Cinema second)
            {
                if (!times.TryGetValue((depot, first.Id), out long outbound) ||
                    !times.TryGetValue((first.Id, second.Id), out long between) ||
                    !times.TryGetValue((second.Id, depot), out long inbound))
                    return null;

                checked
                {
                    var one = new Visit(first, departure + outbound);
                    if (one.Finish > first.Close) return null;
                    var two = new Visit(second, one.Finish + between);
                    if (two.Finish > second.Close) return null;
                    return new Route(one, two, two.Finish + inbound);
                }
            }

            try
            {
                Route ab = Evaluate(a, b);
                Route ba = Evaluate(b, a);
                if (ab == null && ba == null) return (verdict, Status.Infeasible, null);
                if (ab == null || (ba != null && (ba.ReturnMinute < ab.ReturnMinute ||
                    (ba.ReturnMinute == ab.ReturnMinute && string.CompareOrdinal(b.Id, a.Id) < 0))))
                    return (verdict, Status.Planned, ba);
                return (verdict, Status.Planned, ab);
            }
            catch (OverflowException)
            {
                return (verdict, Status.InvalidData, null);
            }
        }
    }
}
