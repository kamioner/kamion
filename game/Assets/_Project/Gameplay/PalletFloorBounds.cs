using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class PalletFloorBounds
    {
        // Rear-left origin, +X right, +Y forward. Dimensions already include rotation.
        public readonly struct Placement
        {
            public readonly string Id;
            public readonly int XMm, YMm, WidthMm, DepthMm;

            public Placement(string id, int xMm, int yMm, int widthMm, int depthMm)
            {
                Id = id;
                XMm = xMm;
                YMm = yMm;
                WidthMm = widthMm;
                DepthMm = depthMm;
            }
        }

        // Compatible describes the declaration only. Zero on an edge includes contact.
        public static (CargoFit.Verdict Status,
            IReadOnlyDictionary<string, (long LeftMm, long RightMm, long RearMm, long FrontMm)> ById)
            Check(CargoFit.Feature? declared, int floorWidthMm, int floorDepthMm,
                IReadOnlyList<Placement> placements)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var edges = new Dictionary<string, (long, long, long, long)>(StringComparer.Ordinal);
            var result = new ReadOnlyDictionary<string, (long, long, long, long)>(edges);
            if (status != CargoFit.Verdict.Compatible) return (status, result);

            if (floorWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(floorWidthMm));
            if (floorDepthMm <= 0) throw new ArgumentOutOfRangeException(nameof(floorDepthMm));
            if (placements == null) throw new ArgumentNullException(nameof(placements));

            foreach (var p in placements)
            {
                if (string.IsNullOrWhiteSpace(p.Id))
                    throw new ArgumentException("Missing placement ID.", nameof(placements));
                if (p.WidthMm <= 0 || p.DepthMm <= 0)
                    throw new ArgumentException("Dimensions must be positive.", nameof(placements));

                // Widen before negation and addition. Add rejects duplicate IDs.
                long x = p.XMm, y = p.YMm;
                edges.Add(p.Id, (Math.Max(0, -x), Math.Max(0, x + p.WidthMm - floorWidthMm),
                    Math.Max(0, -y), Math.Max(0, y + p.DepthMm - floorDepthMm)));
            }
            return (status, result);
        }
    }
}
