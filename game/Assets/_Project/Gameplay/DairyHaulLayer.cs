using System;

namespace Game.Gameplay
{
    public static class DairyHaulLayer
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, Infeasible, Success }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int LengthMm, WidthMm, BaseHeightMm, MaxHeightMm;
            public readonly long TareG, MaxGrossG;

            public Pallet(string id, int lengthMm, int widthMm, int baseHeightMm,
                long tareG, int maxHeightMm, long maxGrossG)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
                BaseHeightMm = baseHeightMm;
                TareG = tareG;
                MaxHeightMm = maxHeightMm;
                MaxGrossG = maxGrossG;
            }
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly int LengthMm, WidthMm, HeightMm;
            public readonly long MassG;

            public Crate(string id, int lengthMm, int widthMm, int heightMm, long massG)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
                HeightMm = heightMm;
                MassG = massG;
            }
        }

        public readonly struct Layout
        {
            public readonly string PalletId, CrateId;
            public readonly bool Rotated;
            public readonly int Columns, Rows, Layers, UsedLayers, LastLayerCount;
            public readonly long PerLayer, Capacity, HeightMm, GrossG;

            internal Layout(string palletId, string crateId, bool rotated,
                int columns, int rows, long perLayer, int layers, long capacity,
                int usedLayers, int lastLayerCount, long heightMm, long grossG)
            {
                PalletId = palletId;
                CrateId = crateId;
                Rotated = rotated;
                Columns = columns;
                Rows = rows;
                PerLayer = perLayer;
                Layers = layers;
                Capacity = capacity;
                UsedLayers = usedLayers;
                LastLayerCount = lastLayerCount;
                HeightMm = heightMm;
                GrossG = grossG;
            }
        }

        // Uniform rectangular crates, both deck orientations. Equal capacity keeps
        // the unrotated layout. Gross mass equal to the limit still fits.
        public static (CargoFit.Verdict Fit, Outcome Status, Layout? Plan) Calculate(
            CargoFit.Feature? declared, Pallet pallet, Crate crate)
        {
            var fit = CargoFit.Check(
                CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, fit == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible, null);

            if (string.IsNullOrWhiteSpace(pallet.Id) || string.IsNullOrWhiteSpace(crate.Id) ||
                pallet.LengthMm <= 0 || pallet.WidthMm <= 0 || pallet.BaseHeightMm < 0 ||
                pallet.MaxHeightMm <= 0 || pallet.TareG < 0 || pallet.MaxGrossG <= 0 ||
                crate.LengthMm <= 0 || crate.WidthMm <= 0 || crate.HeightMm <= 0 || crate.MassG <= 0)
                return (fit, Outcome.InvalidInput, null);

            if (pallet.BaseHeightMm >= pallet.MaxHeightMm || pallet.TareG >= pallet.MaxGrossG)
                return (fit, Outcome.Infeasible, null);

            int layers = (pallet.MaxHeightMm - pallet.BaseHeightMm) / crate.HeightMm;
            long byMass = (pallet.MaxGrossG - pallet.TareG) / crate.MassG;
            if (layers <= 0 || byMass <= 0)
                return (fit, Outcome.Infeasible, null);

            var straight = Grid(pallet.LengthMm, pallet.WidthMm, crate.LengthMm, crate.WidthMm);
            var turned = Grid(pallet.LengthMm, pallet.WidthMm, crate.WidthMm, crate.LengthMm);
            long straightCap = Capacity(straight.PerLayer, layers, byMass);
            long turnedCap = Capacity(turned.PerLayer, layers, byMass);
            if (straightCap == 0 && turnedCap == 0)
                return (fit, Outcome.Infeasible, null);

            bool rotated = turnedCap > straightCap;
            var grid = rotated ? turned : straight;
            long capacity = rotated ? turnedCap : straightCap;
            int usedLayers = checked((int)(1 + (capacity - 1) / grid.PerLayer));
            int lastLayer = checked((int)(1 + (capacity - 1) % grid.PerLayer));
            long height = pallet.BaseHeightMm + (long)usedLayers * crate.HeightMm;
            long gross = checked(pallet.TareG + capacity * crate.MassG);
            return (fit, Outcome.Success, new Layout(
                pallet.Id, crate.Id, rotated, grid.Columns, grid.Rows, grid.PerLayer,
                layers, capacity, usedLayers, lastLayer, height, gross));
        }

        static (int Columns, int Rows, long PerLayer) Grid(
            int palletLengthMm, int palletWidthMm, int crateLengthMm, int crateWidthMm)
        {
            int columns = palletLengthMm / crateLengthMm;
            int rows = palletWidthMm / crateWidthMm;
            return (columns, rows, (long)columns * rows);
        }

        static long Capacity(long perLayer, int layers, long byMass)
        {
            if (perLayer <= 0) return 0;
            long bySpace = perLayer > long.MaxValue / layers
                ? long.MaxValue
                : perLayer * layers;
            return Math.Min(bySpace, byMass);
        }
    }
}
