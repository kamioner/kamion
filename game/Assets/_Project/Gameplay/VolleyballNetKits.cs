using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Counts serviceable volleyball nets by width class and shared serviceable antennas,
    /// then forms complete court kits (1 net of a class + 2 antennas) without pairing when
    /// any required piece is missing.
    /// </summary>
    public static class VolleyballNetKits
    {
        public readonly struct WidthClass
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly long RequiredCourts;

            public WidthClass(string id, int widthMm, long requiredCourts)
            {
                Id = id;
                WidthMm = widthMm;
                RequiredCourts = requiredCourts;
            }
        }

        public readonly struct Net
        {
            public readonly string Id;
            public readonly string WidthClassId;
            public readonly bool Serviceable;

            public Net(string id, string widthClassId, bool serviceable)
            {
                Id = id;
                WidthClassId = widthClassId;
                Serviceable = serviceable;
            }
        }

        public readonly struct Antenna
        {
            public readonly string Id;
            public readonly bool Serviceable;

            public Antenna(string id, bool serviceable)
            {
                Id = id;
                Serviceable = serviceable;
            }
        }

        public readonly struct Kit : IEquatable<Kit>
        {
            public readonly string WidthClassId;
            public readonly string NetId;
            public readonly string FirstAntennaId;
            public readonly string SecondAntennaId;

            public Kit(string widthClassId, string netId, string firstAntennaId, string secondAntennaId)
            {
                WidthClassId = widthClassId;
                NetId = netId;
                FirstAntennaId = firstAntennaId;
                SecondAntennaId = secondAntennaId;
            }

            public bool Equals(Kit other) =>
                string.Equals(WidthClassId, other.WidthClassId, StringComparison.Ordinal) &&
                string.Equals(NetId, other.NetId, StringComparison.Ordinal) &&
                string.Equals(FirstAntennaId, other.FirstAntennaId, StringComparison.Ordinal) &&
                string.Equals(SecondAntennaId, other.SecondAntennaId, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is Kit other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = 17;
                    hash = hash * 31 + (WidthClassId == null ? 0 : StringComparer.Ordinal.GetHashCode(WidthClassId));
                    hash = hash * 31 + (NetId == null ? 0 : StringComparer.Ordinal.GetHashCode(NetId));
                    hash = hash * 31 + (FirstAntennaId == null ? 0 : StringComparer.Ordinal.GetHashCode(FirstAntennaId));
                    hash = hash * 31 + (SecondAntennaId == null ? 0 : StringComparer.Ordinal.GetHashCode(SecondAntennaId));
                    return hash;
                }
            }

            public override string ToString() =>
                $"Kit({WidthClassId}, {NetId}, {FirstAntennaId}, {SecondAntennaId})";
        }

        public sealed class ClassBalance
        {
            public readonly string WidthClassId;
            public readonly int WidthMm;
            public readonly long RequiredCourts;
            public readonly long ServiceableNets;
            public readonly long Kits;
            public readonly long LooseNets;
            public readonly long MissingKits;
            public readonly long MissingNets;
            public readonly IReadOnlyList<string> LooseNetIds;

            internal ClassBalance(
                string widthClassId,
                int widthMm,
                long requiredCourts,
                long serviceableNets,
                long kits,
                List<string> looseNetIds)
            {
                WidthClassId = widthClassId;
                WidthMm = widthMm;
                RequiredCourts = requiredCourts;
                ServiceableNets = serviceableNets;
                Kits = kits;
                LooseNets = looseNetIds.Count;
                MissingKits = requiredCourts > kits ? requiredCourts - kits : 0L;
                MissingNets = requiredCourts > serviceableNets ? requiredCourts - serviceableNets : 0L;
                LooseNetIds = looseNetIds.AsReadOnly();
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

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long TotalRequiredCourts;
            public readonly long TotalRequiredAntennas;
            public readonly long TotalServiceableNets;
            public readonly long TotalServiceableAntennas;
            public readonly long TotalKits;
            public readonly long TotalMissingKits;
            public readonly long TotalMissingAntennas;
            public readonly IReadOnlyList<Kit> Kits;
            public readonly IReadOnlyList<ClassBalance> ByWidthClass;
            public readonly IReadOnlyList<string> LooseNetIds;
            public readonly IReadOnlyList<string> LooseAntennaIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalRequiredCourts,
                long totalRequiredAntennas,
                long totalServiceableNets,
                long totalServiceableAntennas,
                long totalKits,
                long totalMissingKits,
                long totalMissingAntennas,
                List<Kit> kits,
                List<ClassBalance> byWidthClass,
                List<string> looseNetIds,
                List<string> looseAntennaIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalRequiredCourts = totalRequiredCourts;
                TotalRequiredAntennas = totalRequiredAntennas;
                TotalServiceableNets = totalServiceableNets;
                TotalServiceableAntennas = totalServiceableAntennas;
                TotalKits = totalKits;
                TotalMissingKits = totalMissingKits;
                TotalMissingAntennas = totalMissingAntennas;
                Kits = kits == null ? Array.Empty<Kit>() : kits.AsReadOnly();
                ByWidthClass = byWidthClass == null
                    ? Array.Empty<ClassBalance>()
                    : byWidthClass.AsReadOnly();
                LooseNetIds = looseNetIds == null
                    ? Array.Empty<string>()
                    : looseNetIds.AsReadOnly();
                LooseAntennaIds = looseAntennaIds == null
                    ? Array.Empty<string>()
                    : looseAntennaIds.AsReadOnly();
            }

            public bool HasInventory =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class ClassBucket
        {
            public readonly WidthClass WidthClass;
            public readonly List<string> Nets = new List<string>();
            public int AllocatedKits;

            public ClassBucket(WidthClass widthClass)
            {
                WidthClass = widthClass;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(
                state, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null, null, null, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L, 0L, 0L,
                null, null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any inventory work.
        /// Unknown or Incompatible returns the verdict without a kit result.
        /// Invalid identifiers, references, ranges or overflow yield <see cref="Status.InvalidData"/>.
        /// A valid inventory that cannot meet required court kits is <see cref="Status.Shortage"/>.
        /// Input collections are not mutated. Ties are resolved by ordinal IDs.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<WidthClass> widthClasses,
            IReadOnlyList<Net> nets,
            IReadOnlyList<Antenna> antennas)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (widthClasses == null || nets == null || antennas == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, ClassBucket>(StringComparer.Ordinal);
            long totalRequiredCourts = 0L;
            long totalRequiredAntennas = 0L;

            try
            {
                checked
                {
                    for (int i = 0; i < widthClasses.Count; i++)
                    {
                        WidthClass wc = widthClasses[i];
                        if (!IsValidId(wc.Id) || wc.WidthMm <= 0 || wc.RequiredCourts < 0)
                            return Invalid(fit.Status, fit.Missing);
                        if (buckets.ContainsKey(wc.Id))
                            return Invalid(fit.Status, fit.Missing);

                        totalRequiredCourts += wc.RequiredCourts;
                        buckets.Add(wc.Id, new ClassBucket(wc));
                    }

                    totalRequiredAntennas = totalRequiredCourts * 2L;
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var netIds = new HashSet<string>(StringComparer.Ordinal);
            long totalServiceableNets = 0L;
            for (int i = 0; i < nets.Count; i++)
            {
                Net net = nets[i];
                if (!IsValidId(net.Id) || !netIds.Add(net.Id) || !IsValidId(net.WidthClassId))
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(net.WidthClassId, out ClassBucket bucket))
                    return Invalid(fit.Status, fit.Missing);
                if (net.Serviceable)
                {
                    bucket.Nets.Add(net.Id);
                    totalServiceableNets++;
                }
            }

            var antennaIds = new HashSet<string>(StringComparer.Ordinal);
            var serviceableAntennas = new List<string>();
            for (int i = 0; i < antennas.Count; i++)
            {
                Antenna antenna = antennas[i];
                if (!IsValidId(antenna.Id) || !antennaIds.Add(antenna.Id))
                    return Invalid(fit.Status, fit.Missing);
                if (antenna.Serviceable)
                    serviceableAntennas.Add(antenna.Id);
            }

            var ordered = new List<ClassBucket>(buckets.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.WidthClass.Id, b.WidthClass.Id));
            for (int c = 0; c < ordered.Count; c++)
                ordered[c].Nets.Sort(StringComparer.Ordinal);
            serviceableAntennas.Sort(StringComparer.Ordinal);

            int antennaCursor = 0;
            var kits = new List<Kit>();

            // Phase 1: satisfy required courts per width class (ordinal ID order)
            // so spare nets of an earlier class cannot starve required courts of a later class.
            for (int c = 0; c < ordered.Count; c++)
            {
                ClassBucket bucket = ordered[c];
                int availablePairs = (serviceableAntennas.Count - antennaCursor) / 2;
                long need = bucket.WidthClass.RequiredCourts;
                int netCap = bucket.Nets.Count;
                int target = netCap < availablePairs ? netCap : availablePairs;
                int count = need < target ? (int)need : target;

                for (int i = 0; i < count; i++)
                {
                    kits.Add(new Kit(
                        bucket.WidthClass.Id,
                        bucket.Nets[i],
                        serviceableAntennas[antennaCursor],
                        serviceableAntennas[antennaCursor + 1]));
                    antennaCursor += 2;
                }
                bucket.AllocatedKits = count;
            }

            // Phase 2: pair any leftover serviceable nets with leftover pairs of antennas.
            for (int c = 0; c < ordered.Count; c++)
            {
                ClassBucket bucket = ordered[c];
                int remainingNets = bucket.Nets.Count - bucket.AllocatedKits;
                int availablePairs = (serviceableAntennas.Count - antennaCursor) / 2;
                int extra = remainingNets < availablePairs ? remainingNets : availablePairs;

                for (int i = 0; i < extra; i++)
                {
                    int netIndex = bucket.AllocatedKits + i;
                    kits.Add(new Kit(
                        bucket.WidthClass.Id,
                        bucket.Nets[netIndex],
                        serviceableAntennas[antennaCursor],
                        serviceableAntennas[antennaCursor + 1]));
                    antennaCursor += 2;
                }
                bucket.AllocatedKits += extra;
            }

            var byWidthClass = new List<ClassBalance>(ordered.Count);
            var looseNets = new List<string>();
            long totalKits = 0L;
            long totalMissingKits = 0L;

            try
            {
                checked
                {
                    for (int c = 0; c < ordered.Count; c++)
                    {
                        ClassBucket bucket = ordered[c];
                        var leftover = new List<string>();
                        for (int i = bucket.AllocatedKits; i < bucket.Nets.Count; i++)
                            leftover.Add(bucket.Nets[i]);

                        var balance = new ClassBalance(
                            bucket.WidthClass.Id,
                            bucket.WidthClass.WidthMm,
                            bucket.WidthClass.RequiredCourts,
                            bucket.Nets.Count,
                            bucket.AllocatedKits,
                            leftover);

                        totalKits += balance.Kits;
                        totalMissingKits += balance.MissingKits;
                        byWidthClass.Add(balance);
                        looseNets.AddRange(leftover);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            var looseAntennas = new List<string>();
            for (int i = antennaCursor; i < serviceableAntennas.Count; i++)
                looseAntennas.Add(serviceableAntennas[i]);

            kits.Sort((a, b) =>
            {
                int wc = string.CompareOrdinal(a.WidthClassId, b.WidthClassId);
                if (wc != 0) return wc;
                int net = string.CompareOrdinal(a.NetId, b.NetId);
                if (net != 0) return net;
                int first = string.CompareOrdinal(a.FirstAntennaId, b.FirstAntennaId);
                return first != 0
                    ? first
                    : string.CompareOrdinal(a.SecondAntennaId, b.SecondAntennaId);
            });
            looseNets.Sort(StringComparer.Ordinal);
            looseAntennas.Sort(StringComparer.Ordinal);

            long totalServiceableAntennas = serviceableAntennas.Count;
            long totalMissingAntennas = totalRequiredAntennas > totalServiceableAntennas
                ? totalRequiredAntennas - totalServiceableAntennas
                : 0L;

            Status state = totalMissingKits == 0L ? Status.Complete : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                totalRequiredCourts,
                totalRequiredAntennas,
                totalServiceableNets,
                totalServiceableAntennas,
                totalKits,
                totalMissingKits,
                totalMissingAntennas,
                kits,
                byWidthClass,
                looseNets,
                looseAntennas);
        }
    }
}
