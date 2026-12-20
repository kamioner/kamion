using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// B-10003: cuts full curling hack strip segments from palletized strips after trimming
    /// damaged ends. Saw kerf applies exclusively between adjacent segments, so the final
    /// segment may end flush on the trimmed strip edge. All lengths are in mm.
    /// </summary>
    public static class CurlingHackCut
    {
        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Fulfilled,
            Shortage
        }

        public readonly struct Pallet : IEquatable<Pallet>
        {
            public readonly string Id;

            public Pallet(string id)
            {
                Id = id;
            }

            public bool Equals(Pallet other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is Pallet other && Equals(other);

            public override int GetHashCode() =>
                Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
        }

        public readonly struct Strip : IEquatable<Strip>
        {
            public readonly string Id;
            public readonly string PalletId;
            public readonly long LengthMm;
            public readonly long DamagedStartMm;
            public readonly long DamagedEndMm;

            public Strip(string id, string palletId, long lengthMm, long damagedStartMm, long damagedEndMm)
            {
                Id = id;
                PalletId = palletId;
                LengthMm = lengthMm;
                DamagedStartMm = damagedStartMm;
                DamagedEndMm = damagedEndMm;
            }

            public bool Equals(Strip other) =>
                string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                string.Equals(PalletId, other.PalletId, StringComparison.Ordinal) &&
                LengthMm == other.LengthMm &&
                DamagedStartMm == other.DamagedStartMm &&
                DamagedEndMm == other.DamagedEndMm;

            public override bool Equals(object obj) => obj is Strip other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id);
                    h = (h * 397) ^ (PalletId == null ? 0 : StringComparer.Ordinal.GetHashCode(PalletId));
                    h = (h * 397) ^ LengthMm.GetHashCode();
                    h = (h * 397) ^ DamagedStartMm.GetHashCode();
                    h = (h * 397) ^ DamagedEndMm.GetHashCode();
                    return h;
                }
            }
        }

        public readonly struct StripCut : IEquatable<StripCut>
        {
            public readonly string StripId;
            public readonly string PalletId;
            public readonly long LengthMm;
            public readonly long DamagedMm;
            public readonly long UsableMm;
            public readonly long Segments;
            public readonly long Cuts;
            public readonly long UsedMm;
            public readonly long KerfLossMm;
            public readonly long RemainderMm;
            public readonly bool EndsOnEdge;

            internal StripCut(
                string stripId,
                string palletId,
                long lengthMm,
                long damagedMm,
                long usableMm,
                long segments,
                long cuts,
                long usedMm,
                long kerfLossMm,
                long remainderMm,
                bool endsOnEdge)
            {
                StripId = stripId;
                PalletId = palletId;
                LengthMm = lengthMm;
                DamagedMm = damagedMm;
                UsableMm = usableMm;
                Segments = segments;
                Cuts = cuts;
                UsedMm = usedMm;
                KerfLossMm = kerfLossMm;
                RemainderMm = remainderMm;
                EndsOnEdge = endsOnEdge;
            }

            public bool Equals(StripCut other) =>
                string.Equals(StripId, other.StripId, StringComparison.Ordinal) &&
                string.Equals(PalletId, other.PalletId, StringComparison.Ordinal) &&
                LengthMm == other.LengthMm &&
                DamagedMm == other.DamagedMm &&
                UsableMm == other.UsableMm &&
                Segments == other.Segments &&
                Cuts == other.Cuts &&
                UsedMm == other.UsedMm &&
                KerfLossMm == other.KerfLossMm &&
                RemainderMm == other.RemainderMm &&
                EndsOnEdge == other.EndsOnEdge;

            public override bool Equals(object obj) => obj is StripCut other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = StripId == null ? 0 : StringComparer.Ordinal.GetHashCode(StripId);
                    h = (h * 397) ^ (PalletId == null ? 0 : StringComparer.Ordinal.GetHashCode(PalletId));
                    h = (h * 397) ^ LengthMm.GetHashCode();
                    h = (h * 397) ^ DamagedMm.GetHashCode();
                    h = (h * 397) ^ UsableMm.GetHashCode();
                    h = (h * 397) ^ Segments.GetHashCode();
                    h = (h * 397) ^ Cuts.GetHashCode();
                    h = (h * 397) ^ UsedMm.GetHashCode();
                    h = (h * 397) ^ KerfLossMm.GetHashCode();
                    h = (h * 397) ^ RemainderMm.GetHashCode();
                    h = (h * 397) ^ EndsOnEdge.GetHashCode();
                    return h;
                }
            }
        }

        public sealed class PalletSummary
        {
            public string PalletId { get; }
            public long StripCount { get; }
            public long TotalLengthMm { get; }
            public long TotalDamagedMm { get; }
            public long TotalUsableMm { get; }
            public long TotalSegments { get; }
            public long TotalCuts { get; }
            public long TotalUsedMm { get; }
            public long TotalKerfLossMm { get; }
            public long TotalRemainderMm { get; }
            public IReadOnlyList<StripCut> Strips { get; }

            internal PalletSummary(
                string palletId,
                long stripCount,
                long totalLengthMm,
                long totalDamagedMm,
                long totalUsableMm,
                long totalSegments,
                long totalCuts,
                long totalUsedMm,
                long totalKerfLossMm,
                long totalRemainderMm,
                List<StripCut> strips)
            {
                PalletId = palletId;
                StripCount = stripCount;
                TotalLengthMm = totalLengthMm;
                TotalDamagedMm = totalDamagedMm;
                TotalUsableMm = totalUsableMm;
                TotalSegments = totalSegments;
                TotalCuts = totalCuts;
                TotalUsedMm = totalUsedMm;
                TotalKerfLossMm = totalKerfLossMm;
                TotalRemainderMm = totalRemainderMm;
                Strips = strips.Count == 0 ? Array.Empty<StripCut>() : strips.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Status State { get; }
            public IReadOnlyList<CargoFit.Feature> MissingFeatures { get; }
            public bool HasPlan { get; }
            public string Error { get; }
            public long RequiredSegments { get; }
            public long SegmentLengthMm { get; }
            public long KerfMm { get; }
            public long TotalStripCount { get; }
            public long TotalLengthMm { get; }
            public long TotalDamagedMm { get; }
            public long TotalUsableMm { get; }
            public long TotalSegments { get; }
            public long TotalCuts { get; }
            public long TotalUsedMm { get; }
            public long TotalKerfLossMm { get; }
            public long TotalRemainderMm { get; }
            public long MissingToOrder { get; }
            public long SurplusSegments { get; }
            public IReadOnlyList<PalletSummary> Pallets { get; }
            public IReadOnlyList<StripCut> Strips { get; }

            internal Result(
                CargoFit.Verdict verdict,
                Status state,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                bool hasPlan,
                string error,
                long requiredSegments,
                long segmentLengthMm,
                long kerfMm,
                long totalStripCount,
                long totalLengthMm,
                long totalDamagedMm,
                long totalUsableMm,
                long totalSegments,
                long totalCuts,
                long totalUsedMm,
                long totalKerfLossMm,
                long totalRemainderMm,
                long missingToOrder,
                long surplusSegments,
                IReadOnlyList<PalletSummary> pallets,
                IReadOnlyList<StripCut> strips)
            {
                Verdict = verdict;
                State = state;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                HasPlan = hasPlan;
                Error = error;
                RequiredSegments = requiredSegments;
                SegmentLengthMm = segmentLengthMm;
                KerfMm = kerfMm;
                TotalStripCount = totalStripCount;
                TotalLengthMm = totalLengthMm;
                TotalDamagedMm = totalDamagedMm;
                TotalUsableMm = totalUsableMm;
                TotalSegments = totalSegments;
                TotalCuts = totalCuts;
                TotalUsedMm = totalUsedMm;
                TotalKerfLossMm = totalKerfLossMm;
                TotalRemainderMm = totalRemainderMm;
                MissingToOrder = missingToOrder;
                SurplusSegments = surplusSegments;
                Pallets = pallets ?? Array.Empty<PalletSummary>();
                Strips = strips ?? Array.Empty<StripCut>();
            }

            internal static Result Blocked(
                CargoFit.Verdict verdict,
                Status state,
                IReadOnlyList<CargoFit.Feature> missing)
                => new Result(
                    verdict, state, CopyFeatures(missing), false, null,
                    0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L,
                    Array.Empty<PalletSummary>(), Array.Empty<StripCut>());

            internal static Result Invalid(CargoFit.Verdict verdict, string error)
                => new Result(
                    verdict, Status.InvalidData, Array.Empty<CargoFit.Feature>(), false, error,
                    0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L, 0L,
                    Array.Empty<PalletSummary>(), Array.Empty<StripCut>());
        }

        private sealed class PalletAccumulator
        {
            public readonly string PalletId;
            public readonly List<StripCut> Strips = new List<StripCut>();
            public long TotalLengthMm;
            public long TotalDamagedMm;
            public long TotalUsableMm;
            public long TotalSegments;
            public long TotalCuts;
            public long TotalUsedMm;
            public long TotalKerfLossMm;
            public long TotalRemainderMm;

            public PalletAccumulator(string palletId)
            {
                PalletId = palletId;
            }
        }

        /// <summary>
        /// Cuts full hack-block segments of length <paramref name="segmentLengthMm"/> from each
        /// strip after trimming both damaged ends. Saw kerf (<paramref name="kerfMm"/>) applies
        /// only between adjacent segments; the last segment may finish exactly on the trimmed edge.
        /// Invokes <see cref="CargoFit.Check"/> with <see cref="CargoFit.Feature.Pallets"/> before
        /// validating arguments and returns only the verdict when Unknown or Incompatible.
        /// Does not mutate input collections. Pallets and strips are ordered by ID ordinal.
        /// </summary>
        public static Result Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<Pallet> pallets,
            IReadOnlyList<Strip> strips,
            long segmentLengthMm,
            long kerfMm,
            long requiredSegments)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return Result.Blocked(fit.Status, Status.Unknown, fit.Missing);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return Result.Blocked(fit.Status, Status.Incompatible, fit.Missing);

            if (pallets == null)
                return Result.Invalid(fit.Status, "Pallet list is null.");
            if (strips == null)
                return Result.Invalid(fit.Status, "Strip list is null.");
            if (segmentLengthMm <= 0L)
                return Result.Invalid(fit.Status, "Segment length must be positive.");
            if (kerfMm < 0L)
                return Result.Invalid(fit.Status, "Kerf must be non-negative.");
            if (requiredSegments < 0L)
                return Result.Invalid(fit.Status, "Required segment count must be non-negative.");

            var palletMap = new Dictionary<string, PalletAccumulator>(pallets.Count, StringComparer.Ordinal);
            var palletOrder = new List<string>(pallets.Count);
            for (int i = 0; i < pallets.Count; i++)
            {
                string id = pallets[i].Id;
                if (!ValidId(id))
                    return Result.Invalid(fit.Status, "Invalid pallet ID.");
                if (palletMap.ContainsKey(id))
                    return Result.Invalid(fit.Status, "Duplicate pallet ID.");
                palletMap.Add(id, new PalletAccumulator(id));
                palletOrder.Add(id);
            }

            var stripIds = new HashSet<string>(StringComparer.Ordinal);
            var allCuts = new List<StripCut>(strips.Count);
            for (int i = 0; i < strips.Count; i++)
            {
                Strip strip = strips[i];
                if (!ValidId(strip.Id))
                    return Result.Invalid(fit.Status, "Invalid strip ID.");
                if (!stripIds.Add(strip.Id))
                    return Result.Invalid(fit.Status, "Duplicate strip ID.");
                if (!ValidId(strip.PalletId) || !palletMap.TryGetValue(strip.PalletId, out PalletAccumulator pallet))
                    return Result.Invalid(fit.Status, "Strip references an unknown pallet ID.");
                if (strip.LengthMm <= 0L)
                    return Result.Invalid(fit.Status, "Strip length must be positive.");
                if (strip.DamagedStartMm < 0L || strip.DamagedEndMm < 0L)
                    return Result.Invalid(fit.Status, "Damaged end trim must be non-negative.");
                if (strip.DamagedEndMm > strip.LengthMm ||
                    strip.DamagedStartMm > strip.LengthMm - strip.DamagedEndMm)
                    return Result.Invalid(fit.Status, "Damaged ends exceed strip length.");

                long damagedMm = strip.DamagedStartMm + strip.DamagedEndMm;
                long usableMm = strip.LengthMm - damagedMm;

                long segments;
                long cuts;
                long kerfLossMm;
                long usedMm;
                long remainderMm;
                if (usableMm < segmentLengthMm)
                {
                    segments = 0L;
                    cuts = 0L;
                    kerfLossMm = 0L;
                    usedMm = 0L;
                    remainderMm = usableMm;
                }
                else
                {
                    long restMm = usableMm - segmentLengthMm;
                    long extra = kerfMm <= long.MaxValue - segmentLengthMm
                        ? restMm / (segmentLengthMm + kerfMm)
                        : 0L;
                    segments = 1L + extra;
                    cuts = extra;
                    kerfLossMm = extra * kerfMm;
                    usedMm = extra == 0L
                        ? segmentLengthMm
                        : segmentLengthMm + extra * (segmentLengthMm + kerfMm);
                    remainderMm = usableMm - usedMm;
                }

                bool endsOnEdge = segments > 0L && remainderMm == 0L;
                var cut = new StripCut(
                    strip.Id,
                    strip.PalletId,
                    strip.LengthMm,
                    damagedMm,
                    usableMm,
                    segments,
                    cuts,
                    usedMm,
                    kerfLossMm,
                    remainderMm,
                    endsOnEdge);

                allCuts.Add(cut);
                pallet.Strips.Add(cut);
            }

            palletOrder.Sort(StringComparer.Ordinal);
            allCuts.Sort(CompareStripCutById);

            var palletSummaries = new List<PalletSummary>(palletOrder.Count);
            long totalStripCount = 0L;
            long totalLengthMm = 0L;
            long totalDamagedMm = 0L;
            long totalUsableMm = 0L;
            long totalSegments = 0L;
            long totalCuts = 0L;
            long totalUsedMm = 0L;
            long totalKerfLossMm = 0L;
            long totalRemainderMm = 0L;

            try
            {
                for (int i = 0; i < palletOrder.Count; i++)
                {
                    PalletAccumulator acc = palletMap[palletOrder[i]];
                    acc.Strips.Sort(CompareStripCutById);
                    for (int s = 0; s < acc.Strips.Count; s++)
                    {
                        StripCut cut = acc.Strips[s];
                        acc.TotalLengthMm = checked(acc.TotalLengthMm + cut.LengthMm);
                        acc.TotalDamagedMm = checked(acc.TotalDamagedMm + cut.DamagedMm);
                        acc.TotalUsableMm = checked(acc.TotalUsableMm + cut.UsableMm);
                        acc.TotalSegments = checked(acc.TotalSegments + cut.Segments);
                        acc.TotalCuts = checked(acc.TotalCuts + cut.Cuts);
                        acc.TotalUsedMm = checked(acc.TotalUsedMm + cut.UsedMm);
                        acc.TotalKerfLossMm = checked(acc.TotalKerfLossMm + cut.KerfLossMm);
                        acc.TotalRemainderMm = checked(acc.TotalRemainderMm + cut.RemainderMm);
                    }

                    palletSummaries.Add(new PalletSummary(
                        acc.PalletId,
                        acc.Strips.Count,
                        acc.TotalLengthMm,
                        acc.TotalDamagedMm,
                        acc.TotalUsableMm,
                        acc.TotalSegments,
                        acc.TotalCuts,
                        acc.TotalUsedMm,
                        acc.TotalKerfLossMm,
                        acc.TotalRemainderMm,
                        acc.Strips));

                    totalStripCount = checked(totalStripCount + acc.Strips.Count);
                    totalLengthMm = checked(totalLengthMm + acc.TotalLengthMm);
                    totalDamagedMm = checked(totalDamagedMm + acc.TotalDamagedMm);
                    totalUsableMm = checked(totalUsableMm + acc.TotalUsableMm);
                    totalSegments = checked(totalSegments + acc.TotalSegments);
                    totalCuts = checked(totalCuts + acc.TotalCuts);
                    totalUsedMm = checked(totalUsedMm + acc.TotalUsedMm);
                    totalKerfLossMm = checked(totalKerfLossMm + acc.TotalKerfLossMm);
                    totalRemainderMm = checked(totalRemainderMm + acc.TotalRemainderMm);
                }
            }
            catch (OverflowException)
            {
                return Result.Invalid(fit.Status, "Aggregate total overflow.");
            }

            bool fulfilled = totalSegments >= requiredSegments;
            long missingToOrder = fulfilled ? 0L : requiredSegments - totalSegments;
            long surplusSegments = fulfilled ? totalSegments - requiredSegments : 0L;
            Status state = fulfilled ? Status.Fulfilled : Status.Shortage;

            return new Result(
                fit.Status,
                state,
                Array.Empty<CargoFit.Feature>(),
                true,
                null,
                requiredSegments,
                segmentLengthMm,
                kerfMm,
                totalStripCount,
                totalLengthMm,
                totalDamagedMm,
                totalUsableMm,
                totalSegments,
                totalCuts,
                totalUsedMm,
                totalKerfLossMm,
                totalRemainderMm,
                missingToOrder,
                surplusSegments,
                palletSummaries.Count == 0 ? Array.Empty<PalletSummary>() : palletSummaries.AsReadOnly(),
                allCuts.Count == 0 ? Array.Empty<StripCut>() : allCuts.AsReadOnly());
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static int CompareStripCutById(StripCut a, StripCut b) =>
            string.CompareOrdinal(a.StripId, b.StripId);

        private static IReadOnlyList<CargoFit.Feature> CopyFeatures(IReadOnlyList<CargoFit.Feature> source)
        {
            if (source == null || source.Count == 0)
                return Array.Empty<CargoFit.Feature>();
            var copy = new CargoFit.Feature[source.Count];
            for (int i = 0; i < source.Count; i++)
                copy[i] = source[i];
            return Array.AsReadOnly(copy);
        }
    }
}
