using System;

namespace Game.Gameplay
{
    /// <summary>Capacity for one uniform orientation, without mixed rows.</summary>
    public static class PalletRowCapacity
    {
        public readonly struct Layout
        {
            public readonly int Rows;
            public readonly int Columns;
            public readonly bool Rotated;

            // Two positive Int32 dimensions always yield a product that fits Int64.
            public long Count => (long)Rows * Columns;

            internal Layout(int rows, int columns, bool rotated)
            {
                Rows = rows;
                Columns = columns;
                Rotated = rotated;
            }
        }

        /// <summary>
        /// From the rear left corner, columns run right (+x), rows inward (+y).
        /// Only compatible declarations produce a layout, including zero capacity.
        /// </summary>
        public static (CargoFit.Verdict Status, Layout? Grid) Calculate(
            CargoFit.Feature? declared, int floorWidthMm, int floorLengthMm,
            int palletWidthMm, int palletLengthMm, bool allowRotation)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (floorWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(floorWidthMm));
            if (floorLengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(floorLengthMm));
            if (palletWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(palletWidthMm));
            if (palletLengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(palletLengthMm));

            var best = new Layout(floorLengthMm / palletLengthMm, floorWidthMm / palletWidthMm, false);
            if (allowRotation)
            {
                var rotated = new Layout(floorLengthMm / palletWidthMm, floorWidthMm / palletLengthMm, true);
                if (rotated.Count > best.Count) best = rotated;
            }
            return (fit.Status, best);
        }
    }
}
