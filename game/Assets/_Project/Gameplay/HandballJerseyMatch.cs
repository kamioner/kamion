using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Matches handball jerseys with socks (getry) of the same size and team color.
    /// Reports the maximum number of complete kits and leftover quantities of each piece.
    /// Different sizes or colors are never mixed, even when a single piece is missing.
    /// </summary>
    public static class HandballJerseyMatch
    {
        public readonly struct JerseyLot
        {
            public readonly string Id;
            public readonly string SizeId;
            public readonly string ColorId;
            public readonly long Quantity;

            public JerseyLot(string id, string sizeId, string colorId, long quantity)
            {
                Id = id;
                SizeId = sizeId;
                ColorId = colorId;
                Quantity = quantity;
            }
        }

        public readonly struct SocksLot
        {
            public readonly string Id;
            public readonly string SizeId;
            public readonly string ColorId;
            public readonly long Quantity;

            public SocksLot(string id, string sizeId, string colorId, long quantity)
            {
                Id = id;
                SizeId = sizeId;
                ColorId = colorId;
                Quantity = quantity;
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

        public sealed class KindBalance
        {
            public readonly string SizeId;
            public readonly string ColorId;
            public readonly long JerseyCount;
            public readonly long SocksCount;
            public readonly long CompleteSets;
            public readonly long LeftoverJerseys;
            public readonly long LeftoverSocks;

            internal KindBalance(
                string sizeId,
                string colorId,
                long jerseyCount,
                long socksCount,
                long completeSets)
            {
                SizeId = sizeId;
                ColorId = colorId;
                JerseyCount = jerseyCount;
                SocksCount = socksCount;
                CompleteSets = completeSets;
                LeftoverJerseys = jerseyCount - completeSets;
                LeftoverSocks = socksCount - completeSets;
            }
        }

        public sealed class LeftoverLot
        {
            public readonly string LotId;
            public readonly string SizeId;
            public readonly string ColorId;
            public readonly long Quantity;

            internal LeftoverLot(string lotId, string sizeId, string colorId, long quantity)
            {
                LotId = lotId;
                SizeId = sizeId;
                ColorId = colorId;
                Quantity = quantity;
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly long TotalJerseys;
            public readonly long TotalSocks;
            public readonly long TotalCompleteSets;
            public readonly long TotalLeftoverJerseys;
            public readonly long TotalLeftoverSocks;
            public readonly IReadOnlyList<KindBalance> ByKind;
            public readonly IReadOnlyList<LeftoverLot> LeftoverJerseyLots;
            public readonly IReadOnlyList<LeftoverLot> LeftoverSocksLots;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalJerseys,
                long totalSocks,
                long totalCompleteSets,
                long totalLeftoverJerseys,
                long totalLeftoverSocks,
                List<KindBalance> byKind,
                List<LeftoverLot> leftoverJerseyLots,
                List<LeftoverLot> leftoverSocksLots)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalJerseys = totalJerseys;
                TotalSocks = totalSocks;
                TotalCompleteSets = totalCompleteSets;
                TotalLeftoverJerseys = totalLeftoverJerseys;
                TotalLeftoverSocks = totalLeftoverSocks;
                ByKind = byKind == null
                    ? Array.Empty<KindBalance>()
                    : byKind.AsReadOnly();
                LeftoverJerseyLots = leftoverJerseyLots == null
                    ? Array.Empty<LeftoverLot>()
                    : leftoverJerseyLots.AsReadOnly();
                LeftoverSocksLots = leftoverSocksLots == null
                    ? Array.Empty<LeftoverLot>()
                    : leftoverSocksLots.AsReadOnly();
            }

            public bool HasResult =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class KindState
        {
            public readonly string SizeId;
            public readonly string ColorId;
            public long JerseyCount;
            public long SocksCount;
            public long JerseysToUse;
            public long SocksToUse;

            public KindState(string sizeId, string colorId)
            {
                SizeId = sizeId;
                ColorId = colorId;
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
                0L, 0L, 0L, 0L, 0L,
                null, null, null);
        }

        private static Result Invalid(
            CargoFit.Verdict verdict,
            IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(
                Status.InvalidData, verdict, missing,
                0L, 0L, 0L, 0L, 0L,
                null, null, null);

        private static bool TryAdd(long current, long addend, out long result)
        {
            if (addend > long.MaxValue - current)
            {
                result = 0L;
                return false;
            }

            result = current + addend;
            return true;
        }

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any validation or matching.
        /// Unknown or Incompatible returns the verdict without a result.
        /// Invalid identifiers, duplicate lot IDs, negative quantities, or arithmetic overflow
        /// return <see cref="Status.InvalidData"/>.
        /// Valid inputs that leave any unmatched jersey or socks return <see cref="Status.Shortage"/>
        /// together with the maximum complete kits and leftovers. Input collections are never mutated.
        /// Lots of the same size and color are consumed in input order; remaining ties in kind
        /// reports resolve by ordinal SizeId, then ordinal ColorId.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<JerseyLot> jerseys,
            IReadOnlyList<SocksLot> socks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (jerseys == null || socks == null)
                return Invalid(fit.Status, fit.Missing);

            var kinds = new Dictionary<(string SizeId, string ColorId), KindState>();
            var jerseyIds = new HashSet<string>(StringComparer.Ordinal);
            var socksIds = new HashSet<string>(StringComparer.Ordinal);
            long totalJerseys = 0L;
            long totalSocks = 0L;

            for (int i = 0; i < jerseys.Count; i++)
            {
                JerseyLot lot = jerseys[i];
                if (!IsValidId(lot.Id) ||
                    !IsValidId(lot.SizeId) ||
                    !IsValidId(lot.ColorId) ||
                    lot.Quantity < 0L ||
                    !jerseyIds.Add(lot.Id))
                    return Invalid(fit.Status, fit.Missing);

                if (!TryAdd(totalJerseys, lot.Quantity, out totalJerseys))
                    return Invalid(fit.Status, fit.Missing);

                var key = (lot.SizeId, lot.ColorId);
                if (!kinds.TryGetValue(key, out KindState kind))
                {
                    kind = new KindState(lot.SizeId, lot.ColorId);
                    kinds.Add(key, kind);
                }

                if (!TryAdd(kind.JerseyCount, lot.Quantity, out kind.JerseyCount))
                    return Invalid(fit.Status, fit.Missing);
            }

            for (int i = 0; i < socks.Count; i++)
            {
                SocksLot lot = socks[i];
                if (!IsValidId(lot.Id) ||
                    !IsValidId(lot.SizeId) ||
                    !IsValidId(lot.ColorId) ||
                    lot.Quantity < 0L ||
                    !socksIds.Add(lot.Id))
                    return Invalid(fit.Status, fit.Missing);

                if (jerseyIds.Contains(lot.Id))
                    return Invalid(fit.Status, fit.Missing);

                if (!TryAdd(totalSocks, lot.Quantity, out totalSocks))
                    return Invalid(fit.Status, fit.Missing);

                var key = (lot.SizeId, lot.ColorId);
                if (!kinds.TryGetValue(key, out KindState kind))
                {
                    kind = new KindState(lot.SizeId, lot.ColorId);
                    kinds.Add(key, kind);
                }

                if (!TryAdd(kind.SocksCount, lot.Quantity, out kind.SocksCount))
                    return Invalid(fit.Status, fit.Missing);
            }

            var ordered = new List<KindState>(kinds.Values);
            ordered.Sort((a, b) =>
            {
                int bySize = string.CompareOrdinal(a.SizeId, b.SizeId);
                return bySize != 0 ? bySize : string.CompareOrdinal(a.ColorId, b.ColorId);
            });

            var byKind = new List<KindBalance>(ordered.Count);
            long totalCompleteSets = 0L;
            long totalLeftoverJerseys = 0L;
            long totalLeftoverSocks = 0L;

            for (int i = 0; i < ordered.Count; i++)
            {
                KindState kind = ordered[i];
                long sets = kind.JerseyCount < kind.SocksCount ? kind.JerseyCount : kind.SocksCount;
                long leftoverJerseys = kind.JerseyCount - sets;
                long leftoverSocks = kind.SocksCount - sets;

                if (!TryAdd(totalCompleteSets, sets, out totalCompleteSets) ||
                    !TryAdd(totalLeftoverJerseys, leftoverJerseys, out totalLeftoverJerseys) ||
                    !TryAdd(totalLeftoverSocks, leftoverSocks, out totalLeftoverSocks))
                    return Invalid(fit.Status, fit.Missing);

                kind.JerseysToUse = sets;
                kind.SocksToUse = sets;
                byKind.Add(new KindBalance(
                    kind.SizeId,
                    kind.ColorId,
                    kind.JerseyCount,
                    kind.SocksCount,
                    sets));
            }

            var leftoverJerseyLots = new List<LeftoverLot>();
            for (int i = 0; i < jerseys.Count; i++)
            {
                JerseyLot lot = jerseys[i];
                if (lot.Quantity == 0L)
                    continue;

                KindState kind = kinds[(lot.SizeId, lot.ColorId)];
                long used = lot.Quantity < kind.JerseysToUse ? lot.Quantity : kind.JerseysToUse;
                kind.JerseysToUse -= used;
                long leftover = lot.Quantity - used;
                if (leftover > 0L)
                    leftoverJerseyLots.Add(new LeftoverLot(lot.Id, lot.SizeId, lot.ColorId, leftover));
            }

            var leftoverSocksLots = new List<LeftoverLot>();
            for (int i = 0; i < socks.Count; i++)
            {
                SocksLot lot = socks[i];
                if (lot.Quantity == 0L)
                    continue;

                KindState kind = kinds[(lot.SizeId, lot.ColorId)];
                long used = lot.Quantity < kind.SocksToUse ? lot.Quantity : kind.SocksToUse;
                kind.SocksToUse -= used;
                long leftover = lot.Quantity - used;
                if (leftover > 0L)
                    leftoverSocksLots.Add(new LeftoverLot(lot.Id, lot.SizeId, lot.ColorId, leftover));
            }

            Status state = totalLeftoverJerseys == 0L && totalLeftoverSocks == 0L
                ? Status.Complete
                : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                totalJerseys,
                totalSocks,
                totalCompleteSets,
                totalLeftoverJerseys,
                totalLeftoverSocks,
                byKind,
                leftoverJerseyLots,
                leftoverSocksLots);
        }
    }
}
