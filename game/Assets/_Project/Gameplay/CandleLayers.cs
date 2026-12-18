using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleLayers
    {
        public readonly struct Layer
        {
            public readonly string Id;
            public readonly long HeightMm, MassG;

            public Layer(string id, long heightMm, long massG)
            {
                Id = id;
                HeightMm = heightMm;
                MassG = massG;
            }
        }

        public sealed class Trip
        {
            public long PalletHeightMm, TareG;
            public long SeparatorHeightMm, SeparatorMassG;
            public long MaxHeightMm, MaxMassG;
            public IReadOnlyList<Layer> Layers;
            // Each ID identifies one physical layer, usable at most once.
            public IReadOnlyList<string> BottomUp;
        }

        [Flags]
        public enum Stop { None = 0, Height = 1, Mass = 2 }

        public sealed class Load
        {
            public readonly IReadOnlyList<string> Prefix;
            public readonly long HeightMm, MassG;
            public readonly Stop Reasons;
            public readonly bool PalletFits;

            internal Load(List<string> prefix, long height, long mass, Stop reasons, bool palletFits)
            {
                Prefix = prefix.AsReadOnly();
                HeightMm = height;
                MassG = mass;
                Reasons = reasons;
                PalletFits = palletFits;
            }
        }

        // Invalid compatible trips throw ArgumentException, unrepresentable totals
        // throw OverflowException. An oversized bare pallet keeps its own dimensions.
        public static (CargoFit.Verdict Verdict, Load Result) Calculate(CargoFit.Feature? declared, Trip trip)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (trip == null) throw new ArgumentNullException(nameof(trip));
            if (trip.Layers == null || trip.BottomUp == null ||
                trip.PalletHeightMm <= 0 || trip.TareG < 0 ||
                trip.SeparatorHeightMm < 0 || trip.SeparatorMassG < 0 ||
                trip.MaxHeightMm <= 0 || trip.MaxMassG <= 0)
                throw new ArgumentException("Invalid pallet, separator, limits or lists.", nameof(trip));

            var available = new Dictionary<string, Layer>(StringComparer.Ordinal);
            foreach (var layer in trip.Layers)
            {
                if (string.IsNullOrWhiteSpace(layer.Id) || layer.HeightMm <= 0 || layer.MassG <= 0 ||
                    available.ContainsKey(layer.Id))
                    throw new ArgumentException("Invalid or duplicate layer.", nameof(trip));
                available.Add(layer.Id, layer);
            }

            var prefix = new List<string>();
            long height = trip.PalletHeightMm, mass = trip.TareG;
            Stop reasons = Exceeded(trip, height, mass);
            bool palletFits = reasons == Stop.None;
            foreach (string id in trip.BottomUp)
            {
                if (string.IsNullOrWhiteSpace(id) || !available.TryGetValue(id, out var layer))
                    throw new ArgumentException("Empty, unknown or repeated layer ID.", nameof(trip));
                available.Remove(id);
                if (reasons != Stop.None) continue; // Still validate the remaining references.

                long nextHeight = checked(height + layer.HeightMm + (prefix.Count == 0 ? 0 : trip.SeparatorHeightMm));
                long nextMass = checked(mass + layer.MassG + (prefix.Count == 0 ? 0 : trip.SeparatorMassG));
                reasons = Exceeded(trip, nextHeight, nextMass);
                if (reasons != Stop.None) continue;

                prefix.Add(id);
                height = nextHeight;
                mass = nextMass;
            }
            return (fit.Status, new Load(prefix, height, mass, reasons, palletFits));
        }

        static Stop Exceeded(Trip trip, long height, long mass)
        {
            Stop reasons = Stop.None;
            if (height > trip.MaxHeightMm) reasons |= Stop.Height;
            if (mass > trip.MaxMassG) reasons |= Stop.Mass;
            return reasons;
        }
    }
}
