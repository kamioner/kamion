using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// B-9902: dla każdej hali odfiltrowuje piłki unihokeja o twardości w domkniętym
    /// zakresie z danych, pokrywa zapotrzebowanie sprawnymi sztukami i wypisuje ID
    /// poza zakresem. Twardość równa granicy zakresu jest dopuszczalna.
    /// Skala twardości jest fikcyjna (WORKING_VALUE) i pochodzi wyłącznie z danych.
    /// </summary>
    public static class FloorballBallHardness
    {
        public readonly struct Hall
        {
            public readonly string Id;
            public readonly int MinHardness;
            public readonly int MaxHardness;
            public readonly long RequiredBalls;

            public Hall(string id, int minHardness, int maxHardness, long requiredBalls)
            {
                Id = id;
                MinHardness = minHardness;
                MaxHardness = maxHardness;
                RequiredBalls = requiredBalls;
            }
        }

        public readonly struct Ball
        {
            public readonly string Id;
            public readonly string HallId;
            public readonly int Hardness;
            public readonly bool Serviceable;

            public Ball(string id, string hallId, int hardness, bool serviceable)
            {
                Id = id;
                HallId = hallId;
                Hardness = hardness;
                Serviceable = serviceable;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Infeasible,
            Complete
        }

        public sealed class HallBalance
        {
            public readonly string HallId;
            public readonly int MinHardness;
            public readonly int MaxHardness;
            public readonly long RequiredBalls;
            public readonly long InRangeServiceable;
            public readonly long AssignedBalls;
            public readonly long SpareBalls;
            public readonly long MissingBalls;
            public readonly long OutOfRangeBalls;
            public readonly long UnserviceableInRangeBalls;
            public readonly IReadOnlyList<string> AssignedBallIds;
            public readonly IReadOnlyList<string> SpareBallIds;
            public readonly IReadOnlyList<string> UnserviceableInRangeBallIds;
            public readonly IReadOnlyList<string> OutOfRangeBallIds;

            internal HallBalance(
                string hallId,
                int minHardness,
                int maxHardness,
                long requiredBalls,
                long inRangeServiceable,
                List<string> assignedBallIds,
                List<string> spareBallIds,
                List<string> unserviceableInRangeBallIds,
                List<string> outOfRangeBallIds)
            {
                HallId = hallId;
                MinHardness = minHardness;
                MaxHardness = maxHardness;
                RequiredBalls = requiredBalls;
                InRangeServiceable = inRangeServiceable;
                AssignedBalls = assignedBallIds.Count;
                SpareBalls = spareBallIds.Count;
                MissingBalls = requiredBalls > AssignedBalls ? requiredBalls - AssignedBalls : 0L;
                OutOfRangeBalls = outOfRangeBallIds.Count;
                UnserviceableInRangeBalls = unserviceableInRangeBallIds.Count;
                AssignedBallIds = assignedBallIds.AsReadOnly();
                SpareBallIds = spareBallIds.AsReadOnly();
                UnserviceableInRangeBallIds = unserviceableInRangeBallIds.AsReadOnly();
                OutOfRangeBallIds = outOfRangeBallIds.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long TotalRequired;
            public readonly long TotalAssigned;
            public readonly long TotalSpare;
            public readonly long TotalMissing;
            public readonly long TotalOutOfRange;
            public readonly long TotalUnserviceableInRange;
            public readonly IReadOnlyList<HallBalance> ByHall;
            public readonly IReadOnlyList<string> OutOfRangeBallIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalRequired,
                long totalAssigned,
                long totalSpare,
                long totalMissing,
                long totalOutOfRange,
                long totalUnserviceableInRange,
                List<HallBalance> byHall,
                List<string> outOfRangeBallIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalRequired = totalRequired;
                TotalAssigned = totalAssigned;
                TotalSpare = totalSpare;
                TotalMissing = totalMissing;
                TotalOutOfRange = totalOutOfRange;
                TotalUnserviceableInRange = totalUnserviceableInRange;
                ByHall = byHall == null ? Array.Empty<HallBalance>() : byHall.AsReadOnly();
                OutOfRangeBallIds = outOfRangeBallIds == null
                    ? Array.Empty<string>()
                    : outOfRangeBallIds.AsReadOnly();
            }

            public bool HasResult =>
                State == Status.Complete || State == Status.Infeasible;
        }

        private sealed class HallBucket
        {
            public readonly Hall Hall;
            public readonly List<string> InRangeServiceable = new List<string>();
            public readonly List<string> UnserviceableInRange = new List<string>();
            public readonly List<string> OutOfRange = new List<string>();

            public HallBucket(Hall hall)
            {
                Hall = hall;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(
                state, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L,
                null, null);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L,
                null, null);

        /// <summary>
        /// Przed oceną twardości wywołuje <see cref="CargoFit.Check"/> dla palet.
        /// Unknown i Incompatible zwracają werdykt bez wyniku.
        /// Błędne ID, odwołania, ujemna twardość/popyt, odwrócony przedział
        /// albo przepełnienie dają <see cref="Status.InvalidData"/>.
        /// Poprawne dane bez pokrycia wszystkich hal dają <see cref="Status.Infeasible"/>.
        /// Domknięty zakres [MinHardness, MaxHardness] jest włączny.
        /// Wejście nie jest modyfikowane. Przydział i listy ID zachowują kolejność
        /// zdarzeń z wejścia; hale na wyjściu są sortowane po ID ordinal.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Hall> halls,
            IReadOnlyList<Ball> balls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (halls == null || balls == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, HallBucket>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                Hall hall = halls[i];
                if (!IsValidId(hall.Id) ||
                    hall.MinHardness < 0 ||
                    hall.MaxHardness < hall.MinHardness ||
                    hall.RequiredBalls < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (buckets.ContainsKey(hall.Id))
                    return Invalid(fit.Status, fit.Missing);
                buckets.Add(hall.Id, new HallBucket(hall));
            }

            var ballIds = new HashSet<string>(StringComparer.Ordinal);
            var globalOutOfRange = new List<string>();
            for (int i = 0; i < balls.Count; i++)
            {
                Ball ball = balls[i];
                if (!IsValidId(ball.Id) ||
                    !ballIds.Add(ball.Id) ||
                    !IsValidId(ball.HallId) ||
                    ball.Hardness < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(ball.HallId, out HallBucket bucket))
                    return Invalid(fit.Status, fit.Missing);

                bool inRange = ball.Hardness >= bucket.Hall.MinHardness &&
                               ball.Hardness <= bucket.Hall.MaxHardness;
                if (!inRange)
                {
                    bucket.OutOfRange.Add(ball.Id);
                    globalOutOfRange.Add(ball.Id);
                }
                else if (ball.Serviceable)
                {
                    bucket.InRangeServiceable.Add(ball.Id);
                }
                else
                {
                    bucket.UnserviceableInRange.Add(ball.Id);
                }
            }

            var ordered = new List<HallBucket>(buckets.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.Hall.Id, b.Hall.Id));

            var byHall = new List<HallBalance>(ordered.Count);
            long totalRequired = 0L;
            long totalAssigned = 0L;
            long totalSpare = 0L;
            long totalMissing = 0L;
            long totalOutOfRange = 0L;
            long totalUnserviceableInRange = 0L;

            try
            {
                checked
                {
                    for (int h = 0; h < ordered.Count; h++)
                    {
                        HallBucket bucket = ordered[h];
                        int serviceableCount = bucket.InRangeServiceable.Count;
                        int assignCount = bucket.Hall.RequiredBalls < serviceableCount
                            ? (int)bucket.Hall.RequiredBalls
                            : serviceableCount;

                        var assignedIds = new List<string>(assignCount);
                        for (int i = 0; i < assignCount; i++)
                            assignedIds.Add(bucket.InRangeServiceable[i]);

                        var spareIds = new List<string>(serviceableCount - assignCount);
                        for (int i = assignCount; i < serviceableCount; i++)
                            spareIds.Add(bucket.InRangeServiceable[i]);

                        var balance = new HallBalance(
                            bucket.Hall.Id,
                            bucket.Hall.MinHardness,
                            bucket.Hall.MaxHardness,
                            bucket.Hall.RequiredBalls,
                            serviceableCount,
                            assignedIds,
                            spareIds,
                            new List<string>(bucket.UnserviceableInRange),
                            new List<string>(bucket.OutOfRange));

                        totalRequired += balance.RequiredBalls;
                        totalAssigned += balance.AssignedBalls;
                        totalSpare += balance.SpareBalls;
                        totalMissing += balance.MissingBalls;
                        totalOutOfRange += balance.OutOfRangeBalls;
                        totalUnserviceableInRange += balance.UnserviceableInRangeBalls;

                        byHall.Add(balance);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            Status state = totalMissing == 0L ? Status.Complete : Status.Infeasible;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                totalRequired,
                totalAssigned,
                totalSpare,
                totalMissing,
                totalOutOfRange,
                totalUnserviceableInRange,
                byHall,
                globalOutOfRange);
        }
    }
}
