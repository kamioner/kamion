using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetCrate
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Planned }

        public readonly struct Package
        {
            public readonly int LengthMm, WidthMm, HeightMm;
            public readonly long MassG;

            public Package(int lengthMm, int widthMm, int heightMm, long massG)
            {
                LengthMm = lengthMm;
                WidthMm = widthMm;
                HeightMm = heightMm;
                MassG = massG;
            }
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int LengthMm, WidthMm, BaseHeightMm, MaxLoadedHeightMm;
            public readonly long NetPayloadG;

            public Pallet(string id, int lengthMm, int widthMm, int baseHeightMm,
                int maxLoadedHeightMm, long netPayloadG)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
                BaseHeightMm = baseHeightMm;
                MaxLoadedHeightMm = maxLoadedHeightMm;
                NetPayloadG = netPayloadG;
            }
        }

        public readonly struct Plan
        {
            public readonly string PalletId;
            public readonly bool Rotated;
            public readonly int HeightLimitLayers;
            public readonly long PerLayer, Capacity, PalletCount, EmptySlots;

            internal Plan(string id, bool rotated, int layers, long perLayer, long capacity, long count)
            {
                PalletId = id;
                Rotated = rotated;
                HeightLimitLayers = layers;
                PerLayer = perLayer;
                Capacity = capacity;
                // Unikamy przepełnienia zarówno przy zaokrąglaniu, jak i liczeniu wolnych miejsc.
                PalletCount = 1 + (count - 1) / capacity;
                EmptySlots = capacity - 1 - (count - 1) % capacity;
            }

            internal bool BetterThan(Plan other)
            {
                if (PalletCount != other.PalletCount) return PalletCount < other.PalletCount;
                if (EmptySlots != other.EmptySlots) return EmptySlots < other.EmptySlots;
                return string.CompareOrdinal(PalletId, other.PalletId) < 0;
            }
        }

        public static (Status Status, Plan? Plan) Choose(CargoFit.Feature? declared,
            Package package, long count, IReadOnlyList<Pallet> pallets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (pallets == null || count <= 0 || package.LengthMm <= 0 ||
                package.WidthMm <= 0 || package.HeightMm <= 0 || package.MassG <= 0)
                return (Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Plan? best = null;
            foreach (var p in pallets)
            {
                if (string.IsNullOrWhiteSpace(p.Id) || !ids.Add(p.Id) || p.LengthMm <= 0 ||
                    p.WidthMm <= 0 || p.BaseHeightMm < 0 || p.MaxLoadedHeightMm <= 0 || p.NetPayloadG < 0)
                    return (Status.InvalidData, null);

                if (p.MaxLoadedHeightMm <= p.BaseHeightMm) continue;
                int layers = (p.MaxLoadedHeightMm - p.BaseHeightMm) / package.HeightMm;
                long normal = (long)(p.LengthMm / package.LengthMm) * (p.WidthMm / package.WidthMm);
                long rotated = (long)(p.LengthMm / package.WidthMm) * (p.WidthMm / package.LengthMm);
                long perLayer = Math.Max(normal, rotated);
                if (layers == 0 || perLayer == 0) continue;

                // Iloczyn trzech wymiarów może przekroczyć Int64. Najpierw porównaj ilorazy.
                long byMass = p.NetPayloadG / package.MassG;
                long capacity = perLayer > byMass / layers ? byMass : perLayer * layers;
                if (capacity == 0) continue;

                var candidate = new Plan(p.Id, rotated > normal, layers, perLayer, capacity, count);
                if (!best.HasValue || candidate.BetterThan(best.Value)) best = candidate;
            }
            return (best.HasValue ? Status.Planned : Status.Infeasible, best);
        }
    }
}
