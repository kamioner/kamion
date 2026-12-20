using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// B-10201 · Strzały według sztywności: dla każdego łucznika filtruje strzały
    /// o spine w domkniętym przedziale z danych, pokrywa zapotrzebowanie sprawnymi
    /// sztukami i wypisuje ID poza zakresem. Sztywność równa granicy jest dopuszczalna.
    /// </summary>
    public static class ArcheryArrowSpine
    {
        public readonly struct Archer
        {
            public readonly string Id;
            public readonly long MinSpine;
            public readonly long MaxSpine;
            public readonly long RequiredArrows;

            public Archer(string id, long minSpine, long maxSpine, long requiredArrows)
            {
                Id = id;
                MinSpine = minSpine;
                MaxSpine = maxSpine;
                RequiredArrows = requiredArrows;
            }
        }

        public readonly struct Arrow
        {
            public readonly string Id;
            public readonly string ArcherId;
            public readonly long Spine;
            public readonly bool Serviceable;

            public Arrow(string id, string archerId, long spine, bool serviceable)
            {
                Id = id;
                ArcherId = archerId;
                Spine = spine;
                Serviceable = serviceable;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Shortage,
            Complete
        }

        public sealed class ArcherBalance
        {
            public readonly string ArcherId;
            public readonly long MinSpine;
            public readonly long MaxSpine;
            public readonly long RequiredArrows;
            public readonly long InRangeServiceable;
            public readonly long AssignedArrows;
            public readonly long SpareArrows;
            public readonly long MissingArrows;
            public readonly long OutOfRangeArrows;
            public readonly long UnserviceableInRangeArrows;
            public readonly IReadOnlyList<string> AssignedArrowIds;
            public readonly IReadOnlyList<string> SpareArrowIds;
            public readonly IReadOnlyList<string> UnserviceableInRangeArrowIds;
            public readonly IReadOnlyList<string> OutOfRangeArrowIds;

            internal ArcherBalance(
                string archerId,
                long minSpine,
                long maxSpine,
                long requiredArrows,
                long inRangeServiceable,
                List<string> assignedArrowIds,
                List<string> spareArrowIds,
                List<string> unserviceableInRangeArrowIds,
                List<string> outOfRangeArrowIds)
            {
                ArcherId = archerId;
                MinSpine = minSpine;
                MaxSpine = maxSpine;
                RequiredArrows = requiredArrows;
                InRangeServiceable = inRangeServiceable;
                AssignedArrows = assignedArrowIds.Count;
                SpareArrows = spareArrowIds.Count;
                MissingArrows = requiredArrows > AssignedArrows ? requiredArrows - AssignedArrows : 0L;
                OutOfRangeArrows = outOfRangeArrowIds.Count;
                UnserviceableInRangeArrows = unserviceableInRangeArrowIds.Count;
                AssignedArrowIds = assignedArrowIds.AsReadOnly();
                SpareArrowIds = spareArrowIds.AsReadOnly();
                UnserviceableInRangeArrowIds = unserviceableInRangeArrowIds.AsReadOnly();
                OutOfRangeArrowIds = outOfRangeArrowIds.AsReadOnly();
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
            public readonly IReadOnlyList<ArcherBalance> ByArcher;
            public readonly IReadOnlyList<string> OutOfRangeArrowIds;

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
                List<ArcherBalance> byArcher,
                List<string> outOfRangeArrowIds)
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
                ByArcher = byArcher == null ? Array.Empty<ArcherBalance>() : byArcher.AsReadOnly();
                OutOfRangeArrowIds = outOfRangeArrowIds == null
                    ? Array.Empty<string>()
                    : outOfRangeArrowIds.AsReadOnly();
            }

            public bool HasResult =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class ArcherBucket
        {
            public readonly Archer Archer;
            public readonly List<string> InRangeServiceable = new List<string>();
            public readonly List<string> UnserviceableInRange = new List<string>();
            public readonly List<string> OutOfRange = new List<string>();

            public ArcherBucket(Archer archer)
            {
                Archer = archer;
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
        /// Przed operacją dla sprzętu na paletach wywołuje CargoFit.Check(Pallets, declared).
        /// Unknown i Incompatible zwracają werdykt bez wyniku (przed walidacją danych).
        /// Błędne identyfikatory, odwołania, ujemny spine/zapotrzebowanie, odwrócony
        /// przedział albo przepełnienie sum dają InvalidData bez wyniku.
        /// Poprawne dane bez pokrycia zapotrzebowania dają Shortage z wynikiem.
        /// Przedział [MinSpine, MaxSpine] jest domknięty; strzała dokładnie na granicy
        /// pokrywa zapotrzebowanie. Wejście nie jest modyfikowane. Klasyfikacja idzie
        /// w kolejności zdarzeń na wejściu; pozostałe remisy rozstrzyga ID ordinal.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Archer> archers,
            IReadOnlyList<Arrow> arrows)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (archers == null || arrows == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, ArcherBucket>(StringComparer.Ordinal);
            for (int i = 0; i < archers.Count; i++)
            {
                Archer archer = archers[i];
                if (!IsValidId(archer.Id) ||
                    archer.MinSpine < 0L ||
                    archer.MaxSpine < archer.MinSpine ||
                    archer.RequiredArrows < 0L)
                    return Invalid(fit.Status, fit.Missing);
                if (buckets.ContainsKey(archer.Id))
                    return Invalid(fit.Status, fit.Missing);
                buckets.Add(archer.Id, new ArcherBucket(archer));
            }

            var arrowIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < arrows.Count; i++)
            {
                Arrow arrow = arrows[i];
                if (!IsValidId(arrow.Id) ||
                    !arrowIds.Add(arrow.Id) ||
                    !IsValidId(arrow.ArcherId) ||
                    arrow.Spine < 0L)
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(arrow.ArcherId, out ArcherBucket bucket))
                    return Invalid(fit.Status, fit.Missing);

                bool inRange = arrow.Spine >= bucket.Archer.MinSpine &&
                               arrow.Spine <= bucket.Archer.MaxSpine;
                if (!inRange)
                {
                    bucket.OutOfRange.Add(arrow.Id);
                }
                else if (arrow.Serviceable)
                {
                    bucket.InRangeServiceable.Add(arrow.Id);
                }
                else
                {
                    bucket.UnserviceableInRange.Add(arrow.Id);
                }
            }

            var ordered = new List<ArcherBucket>(buckets.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.Archer.Id, b.Archer.Id));

            var byArcher = new List<ArcherBalance>(ordered.Count);
            var allOutOfRange = new List<string>();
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
                    for (int a = 0; a < ordered.Count; a++)
                    {
                        ArcherBucket bucket = ordered[a];
                        bucket.InRangeServiceable.Sort(StringComparer.Ordinal);
                        bucket.UnserviceableInRange.Sort(StringComparer.Ordinal);
                        bucket.OutOfRange.Sort(StringComparer.Ordinal);

                        int serviceableCount = bucket.InRangeServiceable.Count;
                        int assignCount = bucket.Archer.RequiredArrows < serviceableCount
                            ? (int)bucket.Archer.RequiredArrows
                            : serviceableCount;

                        var assignedIds = new List<string>(assignCount);
                        for (int i = 0; i < assignCount; i++)
                            assignedIds.Add(bucket.InRangeServiceable[i]);

                        var spareIds = new List<string>(serviceableCount - assignCount);
                        for (int i = assignCount; i < serviceableCount; i++)
                            spareIds.Add(bucket.InRangeServiceable[i]);

                        var balance = new ArcherBalance(
                            bucket.Archer.Id,
                            bucket.Archer.MinSpine,
                            bucket.Archer.MaxSpine,
                            bucket.Archer.RequiredArrows,
                            serviceableCount,
                            assignedIds,
                            spareIds,
                            new List<string>(bucket.UnserviceableInRange),
                            new List<string>(bucket.OutOfRange));

                        totalRequired += balance.RequiredArrows;
                        totalAssigned += balance.AssignedArrows;
                        totalSpare += balance.SpareArrows;
                        totalMissing += balance.MissingArrows;
                        totalOutOfRange += balance.OutOfRangeArrows;
                        totalUnserviceableInRange += balance.UnserviceableInRangeArrows;

                        byArcher.Add(balance);
                        allOutOfRange.AddRange(bucket.OutOfRange);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            allOutOfRange.Sort(StringComparer.Ordinal);

            Status state = totalMissing == 0L ? Status.Complete : Status.Shortage;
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
                byArcher,
                allOutOfRange);
        }
    }
}
