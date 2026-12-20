using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// B-10305: assigns heater stands with closed permissible base-area intervals
    /// [MinAreaMm2, MaxAreaMm2] to heaters processed in ascending base-area order
    /// (ties broken by heater ID ordinal). For each heater, chooses the free matching
    /// stand with the lowest upper limit (ties broken by stand ID ordinal).
    /// Reports all matched pairs, shortages, and unused stands without mutating inputs.
    /// </summary>
    public static class MarketHeaterStandSpan
    {
        public enum Outcome
        {
            FitBlocked,
            InvalidData,
            Infeasible,
            Complete
        }

        public enum ShortageReason
        {
            NoMatchingStand,
            AllMatchingStandsOccupied
        }

        public readonly struct Heater : IEquatable<Heater>
        {
            public readonly string Id;
            public readonly long BaseWidthMm;
            public readonly long BaseDepthMm;

            public Heater(string id, long baseWidthMm, long baseDepthMm)
            {
                Id = id;
                BaseWidthMm = baseWidthMm;
                BaseDepthMm = baseDepthMm;
            }

            public bool Equals(Heater other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                BaseWidthMm == other.BaseWidthMm &&
                BaseDepthMm == other.BaseDepthMm;

            public override bool Equals(object obj) => obj is Heater other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
                    hash = (hash * 397) ^ BaseWidthMm.GetHashCode();
                    hash = (hash * 397) ^ BaseDepthMm.GetHashCode();
                    return hash;
                }
            }
        }

        public readonly struct Stand : IEquatable<Stand>
        {
            public readonly string Id;
            public readonly long MinAreaMm2;
            public readonly long MaxAreaMm2;

            public Stand(string id, long minAreaMm2, long maxAreaMm2)
            {
                Id = id;
                MinAreaMm2 = minAreaMm2;
                MaxAreaMm2 = maxAreaMm2;
            }

            public bool Equals(Stand other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                MinAreaMm2 == other.MinAreaMm2 &&
                MaxAreaMm2 == other.MaxAreaMm2;

            public override bool Equals(object obj) => obj is Stand other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
                    hash = (hash * 397) ^ MinAreaMm2.GetHashCode();
                    hash = (hash * 397) ^ MaxAreaMm2.GetHashCode();
                    return hash;
                }
            }
        }

        public sealed class Pair
        {
            public int SequenceIndex { get; }
            public string HeaterId { get; }
            public long BaseWidthMm { get; }
            public long BaseDepthMm { get; }
            public long BaseAreaMm2 { get; }
            public string StandId { get; }
            public long StandMinAreaMm2 { get; }
            public long StandMaxAreaMm2 { get; }

            internal Pair(
                int sequenceIndex,
                string heaterId,
                long baseWidthMm,
                long baseDepthMm,
                long baseAreaMm2,
                string standId,
                long standMinAreaMm2,
                long standMaxAreaMm2)
            {
                SequenceIndex = sequenceIndex;
                HeaterId = heaterId;
                BaseWidthMm = baseWidthMm;
                BaseDepthMm = baseDepthMm;
                BaseAreaMm2 = baseAreaMm2;
                StandId = standId;
                StandMinAreaMm2 = standMinAreaMm2;
                StandMaxAreaMm2 = standMaxAreaMm2;
            }
        }

        public sealed class Shortage
        {
            public int SequenceIndex { get; }
            public string HeaterId { get; }
            public long BaseWidthMm { get; }
            public long BaseDepthMm { get; }
            public long BaseAreaMm2 { get; }
            public ShortageReason Reason { get; }
            public int TotalMatchingStandCount { get; }
            public int OccupiedMatchingStandCount { get; }

            internal Shortage(
                int sequenceIndex,
                string heaterId,
                long baseWidthMm,
                long baseDepthMm,
                long baseAreaMm2,
                ShortageReason reason,
                int totalMatchingStandCount,
                int occupiedMatchingStandCount)
            {
                SequenceIndex = sequenceIndex;
                HeaterId = heaterId;
                BaseWidthMm = baseWidthMm;
                BaseDepthMm = baseDepthMm;
                BaseAreaMm2 = baseAreaMm2;
                Reason = reason;
                TotalMatchingStandCount = totalMatchingStandCount;
                OccupiedMatchingStandCount = occupiedMatchingStandCount;
            }
        }

        public sealed class UnusedStand
        {
            public string StandId { get; }
            public long MinAreaMm2 { get; }
            public long MaxAreaMm2 { get; }

            internal UnusedStand(string standId, long minAreaMm2, long maxAreaMm2)
            {
                StandId = standId;
                MinAreaMm2 = minAreaMm2;
                MaxAreaMm2 = maxAreaMm2;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Pair> Pairs { get; }
            public IReadOnlyList<Shortage> Shortages { get; }
            public IReadOnlyList<UnusedStand> UnusedStands { get; }
            public long TotalHeaterAreaMm2 { get; }
            public long TotalAssignedAreaMm2 { get; }
            public long TotalShortageAreaMm2 { get; }

            internal Report(
                List<Pair> pairs,
                List<Shortage> shortages,
                List<UnusedStand> unusedStands,
                long totalHeaterAreaMm2,
                long totalAssignedAreaMm2,
                long totalShortageAreaMm2)
            {
                Pairs = pairs.AsReadOnly();
                Shortages = shortages.AsReadOnly();
                UnusedStands = unusedStands.AsReadOnly();
                TotalHeaterAreaMm2 = totalHeaterAreaMm2;
                TotalAssignedAreaMm2 = totalAssignedAreaMm2;
                TotalShortageAreaMm2 = totalShortageAreaMm2;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict FitStatus { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public Outcome Status { get; }
            public string Error { get; }
            public Report Output { get; }

            internal Result(
                CargoFit.Verdict fitStatus,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome status,
                string error,
                Report output)
            {
                FitStatus = fitStatus;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                Status = status;
                Error = error;
                Output = output;
            }
        }

        /// <summary>
        /// Checks <see cref="CargoFit.Feature.Pallets"/> before input validation;
        /// Unknown and Incompatible return <see cref="Outcome.FitBlocked"/> with null Output.
        /// Invalid IDs, ranges, null collections, and Int64 overflows return
        /// <see cref="Outcome.InvalidData"/> with null Output.
        /// Valid heaters are assigned in ascending base-area order (ties broken by heater ID
        /// ordinal) to the free stand whose closed interval covers the area and has the lowest
        /// upper limit (ties broken by stand ID ordinal).
        /// Returns <see cref="Outcome.Complete"/> if every heater receives a stand, or
        /// <see cref="Outcome.Infeasible"/> with pairs, shortages, and unused stands otherwise.
        /// Input collections are never mutated.
        /// </summary>
        public static Result Assign(
            CargoFit.Feature? declared,
            IReadOnlyList<Heater> heaters,
            IReadOnlyList<Stand> stands)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, Outcome.FitBlocked, null, null);

            if (heaters == null)
                return Invalid("Heaters collection is null.");
            if (stands == null)
                return Invalid("Stands collection is null.");

            var standIds = new HashSet<string>(StringComparer.Ordinal);
            for (int j = 0; j < stands.Count; j++)
            {
                var stand = stands[j];
                if (!IsValidId(stand.Id))
                    return Invalid($"Stand at index {j} has an invalid ID.");
                if (!standIds.Add(stand.Id))
                    return Invalid($"Duplicate stand ID '{stand.Id}'.");
                if (stand.MinAreaMm2 < 0L)
                    return Invalid($"Stand '{stand.Id}' has negative minimum area {stand.MinAreaMm2}.");
                if (stand.MaxAreaMm2 <= 0L)
                    return Invalid($"Stand '{stand.Id}' must have positive maximum area.");
                if (stand.MinAreaMm2 > stand.MaxAreaMm2)
                    return Invalid($"Stand '{stand.Id}' has inverted interval [{stand.MinAreaMm2}, {stand.MaxAreaMm2}].");
            }

            var heaterIds = new HashSet<string>(StringComparer.Ordinal);
            var heaterAreas = new long[heaters.Count];
            var order = new int[heaters.Count];
            long totalHeaterAreaMm2 = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < heaters.Count; i++)
                    {
                        var heater = heaters[i];
                        if (!IsValidId(heater.Id))
                            return Invalid($"Heater at index {i} has an invalid ID.");
                        if (!heaterIds.Add(heater.Id))
                            return Invalid($"Duplicate heater ID '{heater.Id}'.");
                        if (heater.BaseWidthMm <= 0L || heater.BaseDepthMm <= 0L)
                            return Invalid($"Heater '{heater.Id}' must have positive base dimensions.");

                        long area = heater.BaseWidthMm * heater.BaseDepthMm;
                        heaterAreas[i] = area;
                        totalHeaterAreaMm2 += area;
                        order[i] = i;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid("Heater base area or total area exceeds Int64 range.");
            }

            Array.Sort(order, (a, b) =>
            {
                int areaCmp = heaterAreas[a].CompareTo(heaterAreas[b]);
                if (areaCmp != 0)
                    return areaCmp;
                return string.CompareOrdinal(heaters[a].Id, heaters[b].Id);
            });

            var used = new bool[stands.Count];
            var pairs = new List<Pair>(Math.Min(heaters.Count, stands.Count));
            var shortages = new List<Shortage>();
            long totalAssignedAreaMm2 = 0L;
            long totalShortageAreaMm2 = 0L;

            try
            {
                checked
                {
                    for (int seq = 0; seq < order.Length; seq++)
                    {
                        int heaterIndex = order[seq];
                        var heater = heaters[heaterIndex];
                        long area = heaterAreas[heaterIndex];

                        int bestStandIndex = -1;
                        long bestMaxArea = 0L;
                        int totalMatching = 0;
                        int occupiedMatching = 0;

                        for (int j = 0; j < stands.Count; j++)
                        {
                            var stand = stands[j];
                            if (area < stand.MinAreaMm2 || area > stand.MaxAreaMm2)
                                continue;

                            totalMatching++;
                            if (used[j])
                            {
                                occupiedMatching++;
                                continue;
                            }

                            if (bestStandIndex < 0 ||
                                stand.MaxAreaMm2 < bestMaxArea ||
                                (stand.MaxAreaMm2 == bestMaxArea &&
                                 string.CompareOrdinal(stand.Id, stands[bestStandIndex].Id) < 0))
                            {
                                bestStandIndex = j;
                                bestMaxArea = stand.MaxAreaMm2;
                            }
                        }

                        if (bestStandIndex >= 0)
                        {
                            used[bestStandIndex] = true;
                            var chosen = stands[bestStandIndex];
                            totalAssignedAreaMm2 += area;

                            pairs.Add(new Pair(
                                seq,
                                heater.Id,
                                heater.BaseWidthMm,
                                heater.BaseDepthMm,
                                area,
                                chosen.Id,
                                chosen.MinAreaMm2,
                                chosen.MaxAreaMm2));
                        }
                        else
                        {
                            totalShortageAreaMm2 += area;
                            ShortageReason reason = totalMatching == 0
                                ? ShortageReason.NoMatchingStand
                                : ShortageReason.AllMatchingStandsOccupied;

                            shortages.Add(new Shortage(
                                seq,
                                heater.Id,
                                heater.BaseWidthMm,
                                heater.BaseDepthMm,
                                area,
                                reason,
                                totalMatching,
                                occupiedMatching));
                        }
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid("Assignment area totals exceed Int64 range.");
            }

            var unusedStands = new List<UnusedStand>();
            for (int j = 0; j < stands.Count; j++)
            {
                if (!used[j])
                {
                    var stand = stands[j];
                    unusedStands.Add(new UnusedStand(stand.Id, stand.MinAreaMm2, stand.MaxAreaMm2));
                }
            }

            unusedStands.Sort((a, b) => string.CompareOrdinal(a.StandId, b.StandId));

            var report = new Report(
                pairs,
                shortages,
                unusedStands,
                totalHeaterAreaMm2,
                totalAssignedAreaMm2,
                totalShortageAreaMm2);

            Outcome outcome = shortages.Count == 0 ? Outcome.Complete : Outcome.Infeasible;
            return new Result(fit.Status, Array.Empty<CargoFit.Feature>(), outcome, null, report);
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id) &&
                   string.Equals(id, id.Trim(), StringComparison.Ordinal);
        }

        private static Result Invalid(string error)
        {
            return new Result(
                CargoFit.Verdict.Compatible,
                Array.Empty<CargoFit.Feature>(),
                Outcome.InvalidData,
                error,
                null);
        }
    }
}
