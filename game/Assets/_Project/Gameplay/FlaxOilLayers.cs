using System;

namespace Game.Gameplay
{
    public static class FlaxOilLayers
    {
        public readonly struct Capacity
        {
            public readonly long Cartons;
            public readonly int FullLayers;
            // Zero when the top layer is full.
            public readonly int PartialLayerCartons;
            public readonly int HeightMm;
            public readonly long GrossG;

            internal Capacity(long cartons, int perLayer, int heightMm, long grossG)
            {
                Cartons = cartons;
                FullLayers = checked((int)(cartons / perLayer));
                PartialLayerCartons = (int)(cartons % perLayer);
                HeightMm = heightMm;
                GrossG = grossG;
            }
        }

        // Compatible with no load means even one carton cannot fit.
        public static (CargoFit.Verdict Verdict, Capacity? Load) Calculate(
            CargoFit.Feature? declared, int palletHeightMm, long tareG,
            int cartonHeightMm, long cartonG, int cartonsPerLayer,
            int maxHeightMm, long maxGrossG)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (palletHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(palletHeightMm));
            if (tareG < 0) throw new ArgumentOutOfRangeException(nameof(tareG));
            if (cartonHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(cartonHeightMm));
            if (cartonG <= 0) throw new ArgumentOutOfRangeException(nameof(cartonG));
            if (cartonsPerLayer <= 0) throw new ArgumentOutOfRangeException(nameof(cartonsPerLayer));
            if (maxHeightMm < 0) throw new ArgumentOutOfRangeException(nameof(maxHeightMm));
            if (maxGrossG < 0) throw new ArgumentOutOfRangeException(nameof(maxGrossG));

            if (maxHeightMm < palletHeightMm || maxGrossG < tareG) return (verdict, null);

            checked
            {
                int layers = (maxHeightMm - palletHeightMm) / cartonHeightMm;
                long cartons = Math.Min((long)layers * cartonsPerLayer, (maxGrossG - tareG) / cartonG);
                if (cartons == 0) return (verdict, null);

                int usedLayers = (int)((cartons - 1) / cartonsPerLayer) + 1;
                return (verdict, new Capacity(cartons, cartonsPerLayer,
                    palletHeightMm + usedLayers * cartonHeightMm, tareG + cartons * cartonG));
            }
        }
    }
}
