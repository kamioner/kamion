using System;

namespace Game.Gameplay
{
    public static class GritDropOrder
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoSolution, Planned }

        // All times are simulation minutes from the same epoch or durations in minutes.
        public readonly struct Drop
        {
            public readonly string Id;
            public readonly int Kg, Opens, Closes, ServiceMinutes, FromTruckMinutes;

            public Drop(string id, int kg, int opens, int closes, int serviceMinutes, int fromTruckMinutes)
            {
                Id = id;
                Kg = kg;
                Opens = opens;
                Closes = closes;
                ServiceMinutes = serviceMinutes;
                FromTruckMinutes = fromTruckMinutes;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && Id == Id.Trim() &&
                Kg > 0 && Opens >= 0 && Closes > Opens && ServiceMinutes >= 0 && FromTruckMinutes >= 0;
        }

        public readonly struct Unload
        {
            public readonly string Id;
            public readonly int Start, End;

            internal Unload(string id, int start, int end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public static (Outcome Status, Unload? First, Unload? Second) Plan(
            CargoFit.Feature? declared, int stockKg, int departure, Drop a, Drop b,
            int aToBMinutes, int bToAMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null, null);

            if (!a.Valid || !b.Valid || a.Id == b.Id || stockKg < 0 || departure < 0 ||
                aToBMinutes < 0 || bToAMinutes < 0)
                return (Outcome.InvalidInput, null, null);

            if ((long)a.Kg + b.Kg > stockKg) return (Outcome.NoSolution, null, null);

            bool ab = TryOrder(a, b, departure, aToBMinutes, out var firstA, out var secondB);
            bool ba = TryOrder(b, a, departure, bToAMinutes, out var firstB, out var secondA);
            if (!ab && !ba) return (Outcome.NoSolution, null, null);
            if (ab && (!ba || secondB.End < secondA.End ||
                (secondB.End == secondA.End && string.CompareOrdinal(a.Id, b.Id) < 0)))
                return (Outcome.Planned, firstA, secondB);

            return (Outcome.Planned, firstB, secondA);
        }

        private static bool TryOrder(Drop a, Drop b, int departure, int travel,
            out Unload first, out Unload second)
        {
            second = default;
            return TryUnload(a, (long)departure + a.FromTruckMinutes, out first) &&
                   TryUnload(b, (long)first.End + travel, out second);
        }

        private static bool TryUnload(Drop drop, long arrival, out Unload unload)
        {
            // With fixed travel times, waiting past opening cannot improve the finish.
            long start = Math.Max(arrival, drop.Opens);
            long end = start + drop.ServiceMinutes;
            if (start >= drop.Closes || end > drop.Closes)
            {
                unload = default;
                return false;
            }

            // Both values now fit inside the supplied Int32 window.
            unload = new Unload(drop.Id, (int)start, (int)end);
            return true;
        }
    }
}
