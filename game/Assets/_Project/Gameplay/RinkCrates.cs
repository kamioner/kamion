using System;

namespace Game.Gameplay
{
    public static class RinkCrates
    {
        public enum Status { Unknown, Incompatible, InvalidData, Infeasible, Ready }

        public struct Crate
        {
            public string Id;
            public int LengthMm, WidthMm, HeightMm, MaxLayers;
            public long MassG;
        }

        public struct Pallet
        {
            public string Id;
            public int LengthMm, WidthMm, BaseHeightMm, MaxGrossHeightMm;
            public long TareG, MaxGrossG;
        }

        public readonly struct Plan
        {
            public readonly bool Rotated;
            public readonly int Columns, Rows;
            public readonly long PerLayer, Layers, Capacity, PalletCount, LastCount, LastGrossG;

            internal Plan(bool rotated, int columns, int rows, long capacity, long count,
                long massG, long tareG)
            {
                Rotated = rotated;
                Columns = columns;
                Rows = rows;
                PerLayer = (long)columns * rows;
                Capacity = capacity;
                Layers = 1 + (capacity - 1) / PerLayer;
                PalletCount = 1 + (count - 1) / capacity;
                LastCount = 1 + (count - 1) % capacity;
                LastGrossG = checked(tareG + LastCount * massG);
            }
        }

        // One definition per type. Both height and mass limits include the pallet.
        public static (Status Status, Plan? Plan) Calculate(CargoFit.Feature? declared,
            Crate crate, Pallet pallet, long count)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (count <= 0 || string.IsNullOrWhiteSpace(crate.Id) || string.IsNullOrWhiteSpace(pallet.Id)
                || crate.LengthMm <= 0 || crate.WidthMm <= 0 || crate.HeightMm <= 0
                || crate.MassG <= 0 || crate.MaxLayers <= 0 || pallet.LengthMm <= 0
                || pallet.WidthMm <= 0 || pallet.BaseHeightMm < 0 || pallet.MaxGrossHeightMm <= 0
                || pallet.TareG < 0 || pallet.MaxGrossG <= 0)
                return (Status.InvalidData, null);

            int columns = pallet.LengthMm / crate.LengthMm;
            int rows = pallet.WidthMm / crate.WidthMm;
            int turnedColumns = pallet.LengthMm / crate.WidthMm;
            int turnedRows = pallet.WidthMm / crate.LengthMm;
            bool rotated = (long)turnedColumns * turnedRows > (long)columns * rows;
            if (rotated)
            {
                columns = turnedColumns;
                rows = turnedRows;
            }

            long perLayer = (long)columns * rows;
            int layers = Math.Min(crate.MaxLayers,
                (pallet.MaxGrossHeightMm - pallet.BaseHeightMm) / crate.HeightMm);
            long byMass = (pallet.MaxGrossG - pallet.TareG) / crate.MassG;
            if (perLayer == 0 || layers <= 0 || byMass <= 0) return (Status.Infeasible, null);

            // Allow a partial top layer. Compare before multiplying to avoid overflow.
            long capacity = perLayer > byMass / layers ? byMass : perLayer * layers;
            return (Status.Ready, new Plan(rotated, columns, rows, capacity, count,
                crate.MassG, pallet.TareG));
        }
    }
}
