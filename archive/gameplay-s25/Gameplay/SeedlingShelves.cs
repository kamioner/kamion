using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingShelves
    {
        public readonly struct Tray
        {
            public readonly string Id;
            public readonly int PlantHeightMm;

            public Tray(string id, int plantHeightMm)
            {
                Id = id;
                PlantHeightMm = plantHeightMm;
            }
        }

        public readonly struct Shelf
        {
            public readonly string TrayId;
            public readonly int BottomMm;
            public readonly int OpeningMm;

            internal Shelf(string trayId, int bottomMm, int openingMm)
            {
                TrayId = trayId;
                BottomMm = bottomMm;
                OpeningMm = openingMm;
            }
        }

        public sealed class Layout
        {
            public IReadOnlyList<Shelf> Shelves { get; }
            public string FirstOutsideId { get; }
            public int UnusedMm { get; }
            public bool Fits => FirstOutsideId == null;

            internal Layout(List<Shelf> shelves, string firstOutsideId, int unusedMm)
            {
                Shelves = shelves.AsReadOnly();
                FirstOutsideId = firstOutsideId;
                UnusedMm = unusedMm;
            }
        }

        // A blocked cargo declaration has no layout. Invalid data throws even
        // when it occurs after the first tray that cannot be placed.
        public static (CargoFit.Verdict Status, Layout Result) Arrange(
            CargoFit.Feature? declared, IReadOnlyList<Tray> trays,
            int limitMm, int stepMm, int clearanceMm, int thicknessMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (trays == null) throw new ArgumentNullException(nameof(trays));
            if (limitMm <= 0) throw new ArgumentOutOfRangeException(nameof(limitMm));
            if (stepMm <= 0) throw new ArgumentOutOfRangeException(nameof(stepMm));
            if (clearanceMm < 0) throw new ArgumentOutOfRangeException(nameof(clearanceMm));
            if (thicknessMm <= 0) throw new ArgumentOutOfRangeException(nameof(thicknessMm));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var shelves = new List<Shelf>();
            int unused = limitMm;
            string firstOutside = null;
            foreach (var tray in trays)
            {
                if (string.IsNullOrWhiteSpace(tray.Id) || !ids.Add(tray.Id))
                    throw new ArgumentException("Missing or duplicate tray ID.", nameof(trays));
                if (tray.PlantHeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(trays), "Plant height must be positive.");
                if (firstOutside != null) continue;

                // Widen before addition. Only dimensions bounded by unused return to int.
                long required = (long)tray.PlantHeightMm + clearanceMm;
                long opening = ((required + stepMm - 1) / stepMm) * stepMm;
                long pitch = opening + thicknessMm;
                if (pitch > unused)
                {
                    firstOutside = tray.Id;
                    continue;
                }

                shelves.Add(new Shelf(tray.Id, limitMm - unused, (int)opening));
                unused -= (int)pitch;
            }
            return (status, new Layout(shelves, firstOutside, unused));
        }
    }
}
