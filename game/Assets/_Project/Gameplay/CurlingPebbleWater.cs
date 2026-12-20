using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Aggregates distilled water demand for curling ice-pebbling sessions per hall and water class,
    /// rounding each (hall, class) group up to whole canisters and reporting the surplus in ml.
    /// Two sessions in the same hall and class share a canister; different halls or different classes
    /// never share canisters.
    /// No canister stock limit exists in B-10006, so valid non-overflowing inputs always yield
    /// <see cref="Status.Complete"/>. Malformed inputs, missing references, out-of-range values,
    /// and arithmetic overflows yield <see cref="Status.InvalidData"/>.
    /// </summary>
    public static class CurlingPebbleWater
    {
        public readonly struct Hall
        {
            public readonly string Id;

            public Hall(string id)
            {
                Id = id;
            }
        }

        public readonly struct WaterClass
        {
            public readonly string Id;
            public readonly long CanisterVolumeMl;

            public WaterClass(string id, long canisterVolumeMl)
            {
                Id = id;
                CanisterVolumeMl = canisterVolumeMl;
            }
        }

        public readonly struct Session
        {
            public readonly string Id;
            public readonly string HallId;
            public readonly string ClassId;
            public readonly long VolumeMl;

            public Session(string id, string hallId, string classId, long volumeMl)
            {
                Id = id;
                HallId = hallId;
                ClassId = classId;
                VolumeMl = volumeMl;
            }
        }

        public sealed class ClassAllocation
        {
            public readonly string HallId;
            public readonly string ClassId;
            public readonly long CanisterVolumeMl;
            public readonly long DemandMl;
            public readonly long CanisterCount;
            public readonly long SuppliedMl;
            public readonly long SurplusMl;
            public readonly IReadOnlyList<string> SessionIds;

            internal ClassAllocation(
                string hallId,
                string classId,
                long canisterVolumeMl,
                long demandMl,
                long canisterCount,
                long suppliedMl,
                long surplusMl,
                List<string> sessionIds)
            {
                HallId = hallId;
                ClassId = classId;
                CanisterVolumeMl = canisterVolumeMl;
                DemandMl = demandMl;
                CanisterCount = canisterCount;
                SuppliedMl = suppliedMl;
                SurplusMl = surplusMl;
                SessionIds = sessionIds == null ? Array.Empty<string>() : sessionIds.AsReadOnly();
            }
        }

        public sealed class HallSummary
        {
            public readonly string HallId;
            public readonly long TotalDemandMl;
            public readonly long TotalCanisters;
            public readonly long TotalSuppliedMl;
            public readonly long TotalSurplusMl;
            public readonly IReadOnlyList<ClassAllocation> ByClass;

            internal HallSummary(
                string hallId,
                long totalDemandMl,
                long totalCanisters,
                long totalSuppliedMl,
                long totalSurplusMl,
                List<ClassAllocation> byClass)
            {
                HallId = hallId;
                TotalDemandMl = totalDemandMl;
                TotalCanisters = totalCanisters;
                TotalSuppliedMl = totalSuppliedMl;
                TotalSurplusMl = totalSurplusMl;
                ByClass = byClass == null ? Array.Empty<ClassAllocation>() : byClass.AsReadOnly();
            }
        }

        public sealed class ClassSummary
        {
            public readonly string ClassId;
            public readonly long CanisterVolumeMl;
            public readonly long TotalDemandMl;
            public readonly long TotalCanisters;
            public readonly long TotalSuppliedMl;
            public readonly long TotalSurplusMl;

            internal ClassSummary(
                string classId,
                long canisterVolumeMl,
                long totalDemandMl,
                long totalCanisters,
                long totalSuppliedMl,
                long totalSurplusMl)
            {
                ClassId = classId;
                CanisterVolumeMl = canisterVolumeMl;
                TotalDemandMl = totalDemandMl;
                TotalCanisters = totalCanisters;
                TotalSuppliedMl = totalSuppliedMl;
                TotalSurplusMl = totalSurplusMl;
            }
        }

        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Complete
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long TotalDemandMl;
            public readonly long TotalCanisters;
            public readonly long TotalSuppliedMl;
            public readonly long TotalSurplusMl;
            public readonly IReadOnlyList<HallSummary> ByHall;
            public readonly IReadOnlyList<ClassSummary> ByClass;
            public readonly IReadOnlyList<ClassAllocation> Allocations;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalDemandMl,
                long totalCanisters,
                long totalSuppliedMl,
                long totalSurplusMl,
                List<HallSummary> byHall,
                List<ClassSummary> byClass,
                List<ClassAllocation> allocations)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalDemandMl = totalDemandMl;
                TotalCanisters = totalCanisters;
                TotalSuppliedMl = totalSuppliedMl;
                TotalSurplusMl = totalSurplusMl;
                ByHall = byHall == null ? Array.Empty<HallSummary>() : byHall.AsReadOnly();
                ByClass = byClass == null ? Array.Empty<ClassSummary>() : byClass.AsReadOnly();
                Allocations = allocations == null ? Array.Empty<ClassAllocation>() : allocations.AsReadOnly();
            }

            public bool HasPlan => State == Status.Complete;
        }

        private readonly struct HallClassKey : IEquatable<HallClassKey>
        {
            public readonly string HallId;
            public readonly string ClassId;

            public HallClassKey(string hallId, string classId)
            {
                HallId = hallId;
                ClassId = classId;
            }

            public bool Equals(HallClassKey other) =>
                string.Equals(HallId, other.HallId, StringComparison.Ordinal) &&
                string.Equals(ClassId, other.ClassId, StringComparison.Ordinal);

            public override bool Equals(object obj) =>
                obj is HallClassKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h1 = StringComparer.Ordinal.GetHashCode(HallId);
                    int h2 = StringComparer.Ordinal.GetHashCode(ClassId);
                    return (h1 * 397) ^ h2;
                }
            }
        }

        private sealed class GroupAccumulator
        {
            public long DemandMl;
            public readonly List<string> SessionIds = new List<string>();
        }

        private sealed class TotalsAccumulator
        {
            public long DemandMl;
            public long Canisters;
            public long SuppliedMl;
            public long SurplusMl;
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(state, verdict, missing, 0L, 0L, 0L, 0L, null, null, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(Status.InvalidData, verdict, missing, 0L, 0L, 0L, 0L, null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation or aggregation.
        /// Unknown or Incompatible returns the verdict without a water plan.
        /// Input collections are never mutated. Session IDs inside each allocation preserve input
        /// event order; halls, classes, and allocations are ordered by ordinal ID.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Hall> halls,
            IReadOnlyList<WaterClass> classes,
            IReadOnlyList<Session> sessions)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (halls == null || classes == null || sessions == null)
                return Invalid(fit.Status, fit.Missing);

            var hallIds = new HashSet<string>(StringComparer.Ordinal);
            var hallOrder = new List<string>(halls.Count);
            for (int i = 0; i < halls.Count; i++)
            {
                string id = halls[i].Id;
                if (!IsValidId(id) || !hallIds.Add(id))
                    return Invalid(fit.Status, fit.Missing);
                hallOrder.Add(id);
            }

            var classVolumes = new Dictionary<string, long>(classes.Count, StringComparer.Ordinal);
            var classOrder = new List<string>(classes.Count);
            for (int i = 0; i < classes.Count; i++)
            {
                WaterClass wc = classes[i];
                if (!IsValidId(wc.Id) || wc.CanisterVolumeMl <= 0L || classVolumes.ContainsKey(wc.Id))
                    return Invalid(fit.Status, fit.Missing);
                classVolumes.Add(wc.Id, wc.CanisterVolumeMl);
                classOrder.Add(wc.Id);
            }

            var seenSessionIds = new HashSet<string>(StringComparer.Ordinal);
            var groups = new Dictionary<HallClassKey, GroupAccumulator>();
            var hallTotals = new Dictionary<string, TotalsAccumulator>(hallOrder.Count, StringComparer.Ordinal);
            var hallAllocations = new Dictionary<string, List<ClassAllocation>>(hallOrder.Count, StringComparer.Ordinal);
            var classTotals = new Dictionary<string, TotalsAccumulator>(classOrder.Count, StringComparer.Ordinal);

            for (int i = 0; i < hallOrder.Count; i++)
            {
                hallTotals.Add(hallOrder[i], new TotalsAccumulator());
                hallAllocations.Add(hallOrder[i], new List<ClassAllocation>());
            }

            for (int i = 0; i < classOrder.Count; i++)
                classTotals.Add(classOrder[i], new TotalsAccumulator());

            long totalDemandMl = 0L;
            long totalCanisters = 0L;
            long totalSuppliedMl = 0L;
            long totalSurplusMl = 0L;
            var allocations = new List<ClassAllocation>();

            try
            {
                checked
                {
                    for (int i = 0; i < sessions.Count; i++)
                    {
                        Session session = sessions[i];
                        if (!IsValidId(session.Id) || !seenSessionIds.Add(session.Id))
                            return Invalid(fit.Status, fit.Missing);

                        if (!IsValidId(session.HallId) || !hallIds.Contains(session.HallId))
                            return Invalid(fit.Status, fit.Missing);

                        if (!IsValidId(session.ClassId) || !classVolumes.ContainsKey(session.ClassId))
                            return Invalid(fit.Status, fit.Missing);

                        if (session.VolumeMl < 0L)
                            return Invalid(fit.Status, fit.Missing);

                        var key = new HallClassKey(session.HallId, session.ClassId);
                        if (!groups.TryGetValue(key, out GroupAccumulator acc))
                        {
                            acc = new GroupAccumulator();
                            groups.Add(key, acc);
                        }

                        acc.DemandMl += session.VolumeMl;
                        acc.SessionIds.Add(session.Id);
                    }

                    hallOrder.Sort(StringComparer.Ordinal);
                    classOrder.Sort(StringComparer.Ordinal);

                    var sortedKeys = new List<HallClassKey>(groups.Keys);
                    sortedKeys.Sort((a, b) =>
                    {
                        int cmp = string.CompareOrdinal(a.HallId, b.HallId);
                        return cmp != 0 ? cmp : string.CompareOrdinal(a.ClassId, b.ClassId);
                    });

                    for (int i = 0; i < sortedKeys.Count; i++)
                    {
                        HallClassKey key = sortedKeys[i];
                        GroupAccumulator acc = groups[key];
                        long canisterVolumeMl = classVolumes[key.ClassId];
                        long demandMl = acc.DemandMl;

                        long canisterCount = 0L;
                        long suppliedMl = 0L;
                        long surplusMl = 0L;

                        if (demandMl > 0L)
                        {
                            long quotient = demandMl / canisterVolumeMl;
                            long remainder = demandMl % canisterVolumeMl;
                            canisterCount = remainder == 0L ? quotient : quotient + 1L;
                            suppliedMl = canisterCount * canisterVolumeMl;
                            surplusMl = suppliedMl - demandMl;
                        }

                        var allocation = new ClassAllocation(
                            key.HallId,
                            key.ClassId,
                            canisterVolumeMl,
                            demandMl,
                            canisterCount,
                            suppliedMl,
                            surplusMl,
                            acc.SessionIds);

                        allocations.Add(allocation);
                        hallAllocations[key.HallId].Add(allocation);

                        TotalsAccumulator ht = hallTotals[key.HallId];
                        ht.DemandMl += demandMl;
                        ht.Canisters += canisterCount;
                        ht.SuppliedMl += suppliedMl;
                        ht.SurplusMl += surplusMl;

                        TotalsAccumulator ct = classTotals[key.ClassId];
                        ct.DemandMl += demandMl;
                        ct.Canisters += canisterCount;
                        ct.SuppliedMl += suppliedMl;
                        ct.SurplusMl += surplusMl;

                        totalDemandMl += demandMl;
                        totalCanisters += canisterCount;
                        totalSuppliedMl += suppliedMl;
                        totalSurplusMl += surplusMl;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var byHall = new List<HallSummary>(hallOrder.Count);
            for (int i = 0; i < hallOrder.Count; i++)
            {
                string hallId = hallOrder[i];
                TotalsAccumulator ht = hallTotals[hallId];
                byHall.Add(new HallSummary(
                    hallId,
                    ht.DemandMl,
                    ht.Canisters,
                    ht.SuppliedMl,
                    ht.SurplusMl,
                    hallAllocations[hallId]));
            }

            var byClass = new List<ClassSummary>(classOrder.Count);
            for (int i = 0; i < classOrder.Count; i++)
            {
                string classId = classOrder[i];
                TotalsAccumulator ct = classTotals[classId];
                byClass.Add(new ClassSummary(
                    classId,
                    classVolumes[classId],
                    ct.DemandMl,
                    ct.Canisters,
                    ct.SuppliedMl,
                    ct.SurplusMl));
            }

            return new Result(
                Status.Complete,
                fit.Status,
                fit.Missing,
                totalDemandMl,
                totalCanisters,
                totalSuppliedMl,
                totalSurplusMl,
                byHall,
                byClass,
                allocations);
        }
    }
}
