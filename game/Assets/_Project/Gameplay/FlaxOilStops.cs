using System;

namespace Game.Gameplay
{
    public static class FlaxOilStops
    {
        public enum Status { Blocked, Invalid, Infeasible, Planned }

        // Continuous simulation minutes. Each shop owns its three outgoing/incoming leg parameters.
        public readonly struct Shop
        {
            public readonly string Id;
            public readonly long Opens, Closes, Service, FromMill, ToOther, ToMill;

            public Shop(string id, long opens, long closes, long service,
                long fromMill, long toOther, long toMill)
            {
                Id = id;
                Opens = opens;
                Closes = closes;
                Service = service;
                FromMill = fromMill;
                ToOther = toOther;
                ToMill = toMill;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && Id == Id.Trim() &&
                Opens >= 0 && Closes > Opens && Service > 0 &&
                FromMill >= 0 && ToOther >= 0 && ToMill >= 0;
        }

        public readonly struct Visit
        {
            public readonly string Id;
            public readonly long Arrival, Start, End;
            public long Wait => Start - Arrival;

            internal Visit(Shop shop, long arrival)
            {
                Id = shop.Id;
                Arrival = arrival;
                Start = Math.Max(arrival, shop.Opens);
                End = checked(Start + shop.Service);
            }
        }

        public readonly struct Route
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

        public static (CargoFit.Verdict Fit, Status State, Route? Plan) Choose(
            CargoFit.Feature? declared, long departure, Shop a, Shop b)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);
            if (departure < 0 || !a.Valid || !b.Valid || a.Id == b.Id)
                return (fit, Status.Invalid, null);

            // Evaluate the ordinal winner first so equal returns keep that order.
            if (string.CompareOrdinal(a.Id, b.Id) > 0)
                (a, b) = (b, a);
            try
            {
                Route? best = Evaluate(departure, a, b);
                Route? reverse = Evaluate(departure, b, a);
                if (!best.HasValue || reverse?.ReturnMinute < best.Value.ReturnMinute)
                    best = reverse;
                return (fit, best.HasValue ? Status.Planned : Status.Infeasible, best);
            }
            catch (OverflowException)
            {
                return (fit, Status.Invalid, null);
            }
        }

        private static Route? Evaluate(long departure, Shop first, Shop second)
        {
            checked
            {
                var one = new Visit(first, departure + first.FromMill);
                if (one.End > first.Closes) return null;
                var two = new Visit(second, one.End + first.ToOther);
                if (two.End > second.Closes) return null;
                return new Route(one, two, two.End + second.ToMill);
            }
        }
    }
}
