using System;

namespace Game.Gameplay
{
    public static class GlazePalletLayers
    {
        public enum Outcome { Blocked, InvalidData, NoCartonFits, Loaded }

        // A single series definition per call. All dimensions and masses are positive.
        public readonly struct Series
        {
            public readonly string Id;
            public readonly int Cartons, PlacesPerLayer, CartonMm, CartonG;
            public readonly int EmptyMm, EmptyG, MaxHeightMm, MaxGrossG;

            public Series(string id, int cartons, int placesPerLayer, int cartonMm, int cartonG,
                int emptyMm, int emptyG, int maxHeightMm, int maxGrossG)
            {
                Id = id;
                Cartons = cartons;
                PlacesPerLayer = placesPerLayer;
                CartonMm = cartonMm;
                CartonG = cartonG;
                EmptyMm = emptyMm;
                EmptyG = emptyG;
                MaxHeightMm = maxHeightMm;
                MaxGrossG = maxGrossG;
            }
        }

        public sealed class Plan
        {
            private readonly Series series;
            public string SeriesId => series.Id;
            public int Capacity { get; }
            public int Count { get; }

            internal Plan(Series series, int capacity)
            {
                this.series = series;
                Capacity = capacity;
                Count = 1 + (series.Cartons - 1) / capacity;
            }

            public (int Cartons, int Layers, int LastLayer, int HeightMm, int GrossG) this[int index]
            {
                get
                {
                    if (index < 0 || index >= Count)
                        throw new ArgumentOutOfRangeException(nameof(index));

                    checked
                    {
                        int cartons = Math.Min(Capacity, series.Cartons - index * Capacity);
                        int layers = 1 + (cartons - 1) / series.PlacesPerLayer;
                        int last = 1 + (cartons - 1) % series.PlacesPerLayer;
                        return (cartons, layers, last, series.EmptyMm + layers * series.CartonMm,
                            series.EmptyG + cartons * series.CartonG);
                    }
                }
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Plan Load) Pack(
            CargoFit.Feature? declared, Series series)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            if (string.IsNullOrWhiteSpace(series.Id) || series.Cartons <= 0 ||
                series.PlacesPerLayer <= 0 || series.CartonMm <= 0 || series.CartonG <= 0 ||
                series.EmptyMm <= 0 || series.EmptyG <= 0 ||
                series.MaxHeightMm <= 0 || series.MaxGrossG <= 0)
                return (fit, Outcome.InvalidData, null);

            // Reject an oversized base before dividing the remaining space.
            if (series.EmptyMm >= series.MaxHeightMm || series.EmptyG >= series.MaxGrossG)
                return (fit, Outcome.NoCartonFits, null);

            int layers = (series.MaxHeightMm - series.EmptyMm) / series.CartonMm;
            int byMass = (series.MaxGrossG - series.EmptyG) / series.CartonG;
            if (layers <= 0 || byMass <= 0)
                return (fit, Outcome.NoCartonFits, null);

            // The product can exceed Int32, but the mass limit bounds the final capacity.
            int capacity = checked((int)Math.Min((long)layers * series.PlacesPerLayer, byMass));
            return (fit, Outcome.Loaded, new Plan(series, capacity));
        }
    }
}
