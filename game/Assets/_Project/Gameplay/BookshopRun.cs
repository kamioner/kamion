using System;

namespace Game.Gameplay
{
    public static class BookshopRun
    {
        public enum Outcome { InvalidData, Infeasible, Scheduled }

        // All times are simulation minutes. ToOther goes from this shop to its peer.
        public readonly struct Shop
        {
            public readonly string Id;
            public readonly long Open, Close, Service, FromPrinter, ToOther, ToBase;

            public Shop(string id, long open, long close, long service,
                long fromPrinter, long toOther, long toBase)
            {
                Id = id;
                Open = open;
                Close = close;
                Service = service;
                FromPrinter = fromPrinter;
                ToOther = toOther;
                ToBase = toBase;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && Id == Id.Trim()
                && Open >= 0 && Close > Open && Service > 0
                && FromPrinter >= 0 && ToOther >= 0 && ToBase >= 0;
        }

        public readonly struct Visit
        {
            public readonly string Id;
            public readonly long Arrival, Start, End;
            public long Waiting => Start - Arrival;

            internal Visit(Shop shop, long arrival)
            {
                Id = shop.Id;
                Arrival = arrival;
                Start = Math.Max(arrival, shop.Open);
                End = checked(Start + shop.Service);
            }
        }

        public sealed class Plan
        {
            public readonly long Departure, Return;
            public readonly Visit First, Second;

            internal Plan(long departure, Visit first, Visit second, long back)
            {
                Departure = departure;
                First = first;
                Second = second;
                Return = back;
            }
        }

        // A blocked cargo declaration has neither an operation outcome nor a plan.
        public static (CargoFit.Verdict Fit, Outcome? Status, Plan Schedule) Choose(
            CargoFit.Feature? declared, long departure, Shop a, Shop b)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);
            int order = string.CompareOrdinal(a.Id, b.Id);
            if (departure < 0 || !a.Valid || !b.Valid || order == 0)
                return (fit, Outcome.InvalidData, null);

            try
            {
                var ab = Evaluate(departure, a, b);
                var ba = Evaluate(departure, b, a);
                if (ab == null && ba == null) return (fit, Outcome.Infeasible, null);
                bool preferAB = ba == null || (ab != null &&
                    (ab.Return < ba.Return || (ab.Return == ba.Return && order < 0)));
                return (fit, Outcome.Scheduled, preferAB ? ab : ba);
            }
            catch (OverflowException)
            {
                return (fit, Outcome.InvalidData, null);
            }
        }

        private static Plan Evaluate(long departure, Shop a, Shop b)
        {
            checked
            {
                var first = new Visit(a, departure + a.FromPrinter);
                if (first.End > a.Close) return null;
                var second = new Visit(b, first.End + a.ToOther);
                if (second.End > b.Close) return null;
                return new Plan(departure, first, second, second.End + b.ToBase);
            }
        }
    }
}
