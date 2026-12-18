using System;

namespace Game.Gameplay
{
    public static class ReamLayers
    {
        public readonly struct Layout
        {
            public readonly bool Rotated;
            public readonly long PerLayer;
            public readonly int Layers;
            public readonly long Capacity;
            public readonly long Pallets;
            public readonly long LastPalletReams;

            internal Layout(bool rotated, long perLayer, int layers, long order)
            {
                Rotated = rotated;
                PerLayer = perLayer;
                Layers = layers;
                Capacity = checked(perLayer * layers);
                // Subtract first so even long.MaxValue orders round up safely.
                Pallets = order == 0 ? 0 : 1 + (order - 1) / Capacity;
                LastPalletReams = order == 0 ? 0 : 1 + (order - 1) % Capacity;
            }
        }

        // Compatible with no layout means even one ream cannot be loaded.
        // Invalid dimensions/counts and unrepresentable capacity throw separately.
        public static (CargoFit.Verdict Verdict, Layout? Plan) Calculate(
            CargoFit.Feature? declared, int palletLengthMm, int palletWidthMm,
            int baseHeightMm, int maxTotalHeightMm, int maxLayers,
            int reamLengthMm, int reamWidthMm, int reamHeightMm,
            bool allowRotation, long orderReams)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            Positive(palletLengthMm, nameof(palletLengthMm));
            Positive(palletWidthMm, nameof(palletWidthMm));
            Positive(maxTotalHeightMm, nameof(maxTotalHeightMm));
            Positive(maxLayers, nameof(maxLayers));
            Positive(reamLengthMm, nameof(reamLengthMm));
            Positive(reamWidthMm, nameof(reamWidthMm));
            Positive(reamHeightMm, nameof(reamHeightMm));
            if (baseHeightMm < 0) throw new ArgumentOutOfRangeException(nameof(baseHeightMm));
            if (orderReams < 0) throw new ArgumentOutOfRangeException(nameof(orderReams));

            int layers = Math.Min(maxLayers, (maxTotalHeightMm - baseHeightMm) / reamHeightMm);
            if (layers <= 0) return (verdict, null);

            long Grid(int length, int width) =>
                (long)(palletLengthMm / length) * (palletWidthMm / width);

            long straight = Grid(reamLengthMm, reamWidthMm);
            long turned = allowRotation ? Grid(reamWidthMm, reamLengthMm) : 0;
            long best = Math.Max(straight, turned);
            if (best == 0) return (verdict, null);

            // Equal grids keep the original orientation.
            return (verdict, new Layout(turned > straight, best, layers, orderReams));
        }

        private static void Positive(int value, string name)
        {
            if (value <= 0) throw new ArgumentOutOfRangeException(name);
        }
    }
}
