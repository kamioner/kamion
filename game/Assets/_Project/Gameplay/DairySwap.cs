using System;

namespace Game.Gameplay
{
    // All times are simulation minutes. Absolute times share one epoch.
    public static class DairySwap
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, Success }

        public readonly struct Shop
        {
            public readonly string Id;
            public readonly long Opens, Closes, Service, FromDairy, ToDairy;

            public Shop(string id, long opens, long closes, long service, long fromDairy, long toDairy)
            {
                Id = id;
                Opens = opens;
                Closes = closes;
                Service = service;
                FromDairy = fromDairy;
                ToDairy = toDairy;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && Opens >= 0 && Opens < Closes
                && Service >= 0 && FromDairy >= 0 && ToDairy >= 0;
        }

        public readonly struct Route
        {
            public readonly string First, Second;
            public readonly long FirstFinish, SecondFinish, TotalLate, ReturnAt;

            internal Route(long start, Shop first, Shop second, long between)
            {
                First = first.Id;
                Second = second.Id;
                checked
                {
                    FirstFinish = Math.Max(start + first.FromDairy, first.Opens) + first.Service;
                    SecondFinish = Math.Max(FirstFinish + between, second.Opens) + second.Service;
                    // Completion must be inside [Opens, Closes) to be on time.
                    TotalLate = Math.Max(0, FirstFinish - (first.Closes - 1))
                              + Math.Max(0, SecondFinish - (second.Closes - 1));
                    ReturnAt = SecondFinish + second.ToDairy;
                }
            }

            internal bool Beats(Route other)
            {
                if (TotalLate != other.TotalLate) return TotalLate < other.TotalLate;
                if (ReturnAt != other.ReturnAt) return ReturnAt < other.ReturnAt;
                return string.CompareOrdinal(First, other.First) < 0;
            }
        }

        public static (Outcome Status, Route? Best, Route? Alternative) Compare(
            long start, Shop a, Shop b, long aToB, long bToA, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null, null);

            if (start < 0 || !a.Valid || !b.Valid || a.Id == b.Id || aToB < 0 || bToA < 0)
                return (Outcome.InvalidInput, null, null);

            try
            {
                var ab = new Route(start, a, b, aToB);
                var ba = new Route(start, b, a, bToA);
                if (ab.Beats(ba)) return (Outcome.Success, ab, ba);
                return (Outcome.Success, ba, ab);
            }
            catch (OverflowException)
            {
                return (Outcome.InvalidInput, null, null);
            }
        }
    }
}
