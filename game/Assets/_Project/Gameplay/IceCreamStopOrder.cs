using System;

namespace Game.Gameplay
{
    public static class IceCreamStopOrder
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long OpensAt, ServiceMinutes, DueAt;

            public Stop(string id, long opensAt, long serviceMinutes, long dueAt)
            {
                Id = id;
                OpensAt = opensAt;
                ServiceMinutes = serviceMinutes;
                DueAt = dueAt;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && ServiceMinutes >= 0;
        }

        public readonly struct Score
        {
            public readonly string FirstId, SecondId;
            public readonly long LateMinutes, FinishedAt;

            internal Score(string first, string second, long lateMinutes, long finishedAt)
            {
                FirstId = first;
                SecondId = second;
                LateMinutes = lateMinutes;
                FinishedAt = finishedAt;
            }

            internal bool Beats(Score other)
            {
                if (LateMinutes != other.LateMinutes) return LateMinutes < other.LateMinutes;
                if (FinishedAt != other.FinishedAt) return FinishedAt < other.FinishedAt;
                return string.CompareOrdinal(FirstId, other.FirstId) < 0;
            }
        }

        // Whole minutes from a common epoch. Null travel time means an unavailable leg.
        public static (Status State, Score? Best, Score? AB, Score? BA) Choose(
            CargoFit.Feature? declared, long departure, Stop a, Stop b,
            long? toA, long? toB, long? aToB, long? bToA)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, null, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, null, null, null);
            if (!a.Valid || !b.Valid || a.Id == b.Id || toA < 0 || toB < 0 || aToB < 0 || bToA < 0)
                return (Status.InvalidInput, null, null, null);

            try
            {
                var ab = Evaluate(departure, a, b, toA, aToB);
                var ba = Evaluate(departure, b, a, toB, bToA);
                if (!ab.HasValue && !ba.HasValue)
                    return (Status.NoSolution, null, null, null);

                var best = ab.HasValue && (!ba.HasValue || ab.Value.Beats(ba.Value)) ? ab : ba;
                return (Status.Success, best, ab, ba);
            }
            catch (OverflowException)
            {
                return (Status.InvalidInput, null, null, null);
            }
        }

        private static Score? Evaluate(long departure, Stop first, Stop second, long? initial, long? between)
        {
            if (!initial.HasValue || !between.HasValue) return null;
            checked
            {
                // Service occupies [start, finish). Finishing at DueAt is on time.
                long end1 = Math.Max(departure + initial.Value, first.OpensAt) + first.ServiceMinutes;
                long end2 = Math.Max(end1 + between.Value, second.OpensAt) + second.ServiceMinutes;
                long late1 = end1 > first.DueAt ? end1 - first.DueAt : 0;
                long late2 = end2 > second.DueAt ? end2 - second.DueAt : 0;
                return new Score(first.Id, second.Id, late1 + late2, end2);
            }
        }
    }
}
