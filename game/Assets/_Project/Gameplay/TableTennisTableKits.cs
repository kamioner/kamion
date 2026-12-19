using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Counts serviceable table-tennis tables and nets by size, then forms complete
    /// kits without pairing a table with a net of another size.
    /// </summary>
    public static class TableTennisTableKits
    {
        public readonly struct Size
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly long RequiredKits;

            public Size(string id, int lengthMm, long requiredKits)
            {
                Id = id;
                LengthMm = lengthMm;
                RequiredKits = requiredKits;
            }
        }

        public readonly struct Table
        {
            public readonly string Id;
            public readonly string SizeId;
            public readonly bool Serviceable;

            public Table(string id, string sizeId, bool serviceable)
            {
                Id = id;
                SizeId = sizeId;
                Serviceable = serviceable;
            }
        }

        public readonly struct Net
        {
            public readonly string Id;
            public readonly string SizeId;
            public readonly bool Serviceable;

            public Net(string id, string sizeId, bool serviceable)
            {
                Id = id;
                SizeId = sizeId;
                Serviceable = serviceable;
            }
        }

        public readonly struct Kit
        {
            public readonly string SizeId;
            public readonly string TableId;
            public readonly string NetId;

            public Kit(string sizeId, string tableId, string netId)
            {
                SizeId = sizeId;
                TableId = tableId;
                NetId = netId;
            }
        }

        public sealed class SizeBalance
        {
            public readonly string SizeId;
            public readonly int LengthMm;
            public readonly long RequiredKits;
            public readonly long ServiceableTables;
            public readonly long ServiceableNets;
            public readonly long Kits;
            public readonly long LooseTables;
            public readonly long LooseNets;
            public readonly long MissingKits;
            public readonly long MissingTables;
            public readonly long MissingNets;
            public readonly IReadOnlyList<string> LooseTableIds;
            public readonly IReadOnlyList<string> LooseNetIds;

            internal SizeBalance(
                string sizeId,
                int lengthMm,
                long requiredKits,
                long serviceableTables,
                long serviceableNets,
                long kits,
                List<string> looseTableIds,
                List<string> looseNetIds)
            {
                SizeId = sizeId;
                LengthMm = lengthMm;
                RequiredKits = requiredKits;
                ServiceableTables = serviceableTables;
                ServiceableNets = serviceableNets;
                Kits = kits;
                LooseTables = looseTableIds.Count;
                LooseNets = looseNetIds.Count;
                MissingKits = requiredKits > kits ? requiredKits - kits : 0L;
                MissingTables = requiredKits > serviceableTables ? requiredKits - serviceableTables : 0L;
                MissingNets = requiredKits > serviceableNets ? requiredKits - serviceableNets : 0L;
                LooseTableIds = looseTableIds.AsReadOnly();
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
            public readonly long TotalKits;
            public readonly long TotalMissingKits;
            public readonly IReadOnlyList<Kit> Kits;
            public readonly IReadOnlyList<SizeBalance> BySize;
            public readonly IReadOnlyList<string> LooseTableIds;
            public readonly IReadOnlyList<string> LooseNetIds;

            internal Result(
                Status state,
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                long totalKits,
                long totalMissingKits,
                List<Kit> kits,
                List<SizeBalance> bySize,
                List<string> looseTableIds,
                List<string> looseNetIds)
            {
                State = state;
                Verdict = verdict;
                MissingFeatures = missingFeatures ?? Array.Empty<CargoFit.Feature>();
                TotalKits = totalKits;
                TotalMissingKits = totalMissingKits;
                Kits = kits == null ? Array.Empty<Kit>() : kits.AsReadOnly();
                BySize = bySize == null ? Array.Empty<SizeBalance>() : bySize.AsReadOnly();
                LooseTableIds = looseTableIds == null
                    ? Array.Empty<string>()
                    : looseTableIds.AsReadOnly();
                LooseNetIds = looseNetIds == null
                    ? Array.Empty<string>()
                    : looseNetIds.AsReadOnly();
            }

            public bool HasInventory =>
                State == Status.Complete || State == Status.Shortage;
        }

        private sealed class SizeBucket
        {
            public readonly Size Size;
            public readonly List<string> Tables = new List<string>();
            public readonly List<string> Nets = new List<string>();

            public SizeBucket(Size size)
            {
                Size = size;
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        private static Result Blocked(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(state, verdict, missing, 0L, 0L, null, null, null, null);
        }

        private static Result Invalid(CargoFit.Verdict verdict, IReadOnlyList<CargoFit.Feature> missing) =>
            new Result(Status.InvalidData, verdict, missing, 0L, 0L, null, null, null, null);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any inventory work.
        /// Unknown or Incompatible returns the verdict without a kit result.
        /// Invalid identifiers, references, ranges or overflow yield <see cref="Status.InvalidData"/>.
        /// A valid inventory that cannot meet required kits is <see cref="Status.Shortage"/>.
        /// Input lists are not mutated. Pairing stays inside one size; leftover ties
        /// follow ordinal IDs.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<Size> sizes,
            IReadOnlyList<Table> tables,
            IReadOnlyList<Net> nets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status, fit.Missing);

            if (sizes == null || tables == null || nets == null)
                return Invalid(fit.Status, fit.Missing);

            var buckets = new Dictionary<string, SizeBucket>(StringComparer.Ordinal);
            for (int i = 0; i < sizes.Count; i++)
            {
                Size size = sizes[i];
                if (!IsValidId(size.Id) || size.LengthMm <= 0 || size.RequiredKits < 0)
                    return Invalid(fit.Status, fit.Missing);
                if (buckets.ContainsKey(size.Id))
                    return Invalid(fit.Status, fit.Missing);
                buckets.Add(size.Id, new SizeBucket(size));
            }

            var tableIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < tables.Count; i++)
            {
                Table table = tables[i];
                if (!IsValidId(table.Id) || !tableIds.Add(table.Id) || !IsValidId(table.SizeId))
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(table.SizeId, out SizeBucket bucket))
                    return Invalid(fit.Status, fit.Missing);
                if (table.Serviceable)
                    bucket.Tables.Add(table.Id);
            }

            var netIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < nets.Count; i++)
            {
                Net net = nets[i];
                if (!IsValidId(net.Id) || !netIds.Add(net.Id) || !IsValidId(net.SizeId))
                    return Invalid(fit.Status, fit.Missing);
                if (!buckets.TryGetValue(net.SizeId, out SizeBucket bucket))
                    return Invalid(fit.Status, fit.Missing);
                if (net.Serviceable)
                    bucket.Nets.Add(net.Id);
            }

            var ordered = new List<SizeBucket>(buckets.Values);
            ordered.Sort((a, b) => string.CompareOrdinal(a.Size.Id, b.Size.Id));

            var kits = new List<Kit>();
            var bySize = new List<SizeBalance>(ordered.Count);
            var looseTables = new List<string>();
            var looseNets = new List<string>();
            long totalKits = 0L;
            long totalMissing = 0L;

            try
            {
                checked
                {
                    for (int s = 0; s < ordered.Count; s++)
                    {
                        SizeBucket bucket = ordered[s];
                        bucket.Tables.Sort(StringComparer.Ordinal);
                        bucket.Nets.Sort(StringComparer.Ordinal);

                        int tableCount = bucket.Tables.Count;
                        int netCount = bucket.Nets.Count;
                        int kitCount = tableCount < netCount ? tableCount : netCount;

                        for (int i = 0; i < kitCount; i++)
                            kits.Add(new Kit(bucket.Size.Id, bucket.Tables[i], bucket.Nets[i]));

                        var leftoverTables = new List<string>();
                        for (int i = kitCount; i < tableCount; i++)
                            leftoverTables.Add(bucket.Tables[i]);
                        var leftoverNets = new List<string>();
                        for (int i = kitCount; i < netCount; i++)
                            leftoverNets.Add(bucket.Nets[i]);

                        var balance = new SizeBalance(
                            bucket.Size.Id,
                            bucket.Size.LengthMm,
                            bucket.Size.RequiredKits,
                            tableCount,
                            netCount,
                            kitCount,
                            leftoverTables,
                            leftoverNets);

                        totalKits += kitCount;
                        totalMissing += balance.MissingKits;
                        bySize.Add(balance);
                        looseTables.AddRange(leftoverTables);
                        looseNets.AddRange(leftoverNets);
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status, fit.Missing);
            }

            kits.Sort((a, b) =>
            {
                int size = string.CompareOrdinal(a.SizeId, b.SizeId);
                if (size != 0) return size;
                int table = string.CompareOrdinal(a.TableId, b.TableId);
                return table != 0 ? table : string.CompareOrdinal(a.NetId, b.NetId);
            });
            looseTables.Sort(StringComparer.Ordinal);
            looseNets.Sort(StringComparer.Ordinal);

            Status state = totalMissing == 0L ? Status.Complete : Status.Shortage;
            return new Result(
                state,
                fit.Status,
                fit.Missing,
                totalKits,
                totalMissing,
                kits,
                bySize,
                looseTables,
                looseNets);
        }
    }
}
