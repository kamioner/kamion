using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletOverlapPairs
    {
        // One layer, origin at rear left. X increases rightwards, Y towards the front.
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int Xmm, Ymm, WidthMm, DepthMm;

            public Pallet(string id, int xMm, int yMm, int widthMm, int depthMm)
            {
                Id = id;
                Xmm = xMm;
                Ymm = yMm;
                WidthMm = widthMm;
                DepthMm = depthMm;
            }
        }

        public readonly struct Pair
        {
            public readonly string FirstId, SecondId;
            public readonly long AreaMm2;

            internal Pair(string firstId, string secondId, long areaMm2)
            {
                FirstId = firstId;
                SecondId = secondId;
                AreaMm2 = areaMm2;
            }
        }

        // Invalid geometry or duplicate IDs throw only after the declaration passes.
        public static (CargoFit.Verdict Status, IReadOnlyList<Pair> Pairs) Check(
            CargoFit.Feature? declared, IReadOnlyList<Pallet> layer, int widthMm, int depthMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Pair>());

            if (layer == null) throw new ArgumentNullException(nameof(layer));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (depthMm <= 0) throw new ArgumentOutOfRangeException(nameof(depthMm));

            var sorted = new Pallet[layer.Count];
            for (int i = 0; i < sorted.Length; i++)
            {
                var p = layer[i];
                if (string.IsNullOrWhiteSpace(p.Id))
                    throw new ArgumentException("Missing pallet ID.", nameof(layer));

                // Subtraction checks the far edges without overflowing Int32.
                if (p.Xmm < 0 || p.Ymm < 0 || p.WidthMm <= 0 || p.DepthMm <= 0 ||
                    p.Xmm > widthMm - p.WidthMm || p.Ymm > depthMm - p.DepthMm)
                    throw new ArgumentOutOfRangeException(nameof(layer), "Invalid pallet bounds.");

                sorted[i] = p;
            }

            Array.Sort(sorted, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            for (int i = 1; i < sorted.Length; i++)
                if (sorted[i - 1].Id == sorted[i].Id)
                    throw new ArgumentException("Duplicate pallet ID.", nameof(layer));

            var pairs = new List<Pair>();
            for (int i = 0; i < sorted.Length; i++)
            {
                var a = sorted[i];
                for (int j = i + 1; j < sorted.Length; j++)
                {
                    var b = sorted[j];
                    int dx = Math.Min(a.Xmm + a.WidthMm, b.Xmm + b.WidthMm) - Math.Max(a.Xmm, b.Xmm);
                    if (dx <= 0) continue;
                    int dy = Math.Min(a.Ymm + a.DepthMm, b.Ymm + b.DepthMm) - Math.Max(a.Ymm, b.Ymm);
                    if (dy > 0) pairs.Add(new Pair(a.Id, b.Id, checked((long)dx * dy)));
                }
            }
            return (status, pairs.AsReadOnly());
        }
    }
}
