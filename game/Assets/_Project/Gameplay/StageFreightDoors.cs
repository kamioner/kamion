using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageFreightDoors
    {
        public enum Orientation { NoRoom, Straight, Rotated }

        public readonly struct Door
        {
            public readonly int WidthMm, HeightMm, SideClearanceMm, VerticalClearanceMm;

            public Door(int widthMm, int heightMm, int sideClearanceMm, int verticalClearanceMm)
            {
                WidthMm = widthMm;
                HeightMm = heightMm;
                SideClearanceMm = sideClearanceMm;
                VerticalClearanceMm = verticalClearanceMm;
            }
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly int WidthMm, DepthMm, HeightMm;
            public readonly bool AllowRotation;

            public Pallet(string id, int widthMm, int depthMm, int heightMm, bool allowRotation)
            {
                Id = id;
                WidthMm = widthMm;
                DepthMm = depthMm;
                HeightMm = heightMm;
                AllowRotation = allowRotation;
            }
        }

        // Status describes the vehicle only. Invalid definitions throw; NoRoom is a valid result.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string Id, Orientation Passage)> Results)
            Check(CargoFit.Feature? declared, Door door, IReadOnlyList<Pallet> pallets)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<(string, Orientation)>());

            if (door.WidthMm <= 0 || door.HeightMm <= 0 ||
                door.SideClearanceMm < 0 || door.VerticalClearanceMm < 0)
                throw new ArgumentOutOfRangeException(nameof(door));
            if (pallets == null) throw new ArgumentNullException(nameof(pallets));
            if (pallets.Count == 0) throw new ArgumentException("Empty load.", nameof(pallets));

            long width = door.WidthMm - 2L * door.SideClearanceMm;
            long height = door.HeightMm - 2L * door.VerticalClearanceMm;
            var results = new (string Id, Orientation Passage)[pallets.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < results.Length; i++)
            {
                Pallet pallet = pallets[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Missing or duplicate pallet ID.", nameof(pallets));
                if (pallet.WidthMm <= 0 || pallet.DepthMm <= 0 || pallet.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(pallets));

                var passage = Orientation.NoRoom;
                if (pallet.HeightMm <= height)
                {
                    if (pallet.WidthMm <= width) passage = Orientation.Straight;
                    else if (pallet.AllowRotation && pallet.DepthMm <= width) passage = Orientation.Rotated;
                }
                results[i] = (pallet.Id, passage);
            }

            Array.Sort(results, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (status, results);
        }
    }
}
