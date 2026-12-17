using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitDoor
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoFit, Fits }
        public enum Orientation { Straight, Rotated90 }

        // Dimensions include the pallet. Side clearance applies on each side.
        public static (Status Outcome, IReadOnlyList<(string Id, Orientation Facing)> Matches) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm, int heightMm,
            int sideClearanceMm, int topClearanceMm, bool allowRotation,
            IReadOnlyList<(string Id, int WidthMm, int HeightMm)> doors)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            var empty = Array.Empty<(string, Orientation)>();
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, empty);

            if (doors == null || widthMm < 0 || depthMm < 0 || heightMm < 0 ||
                sideClearanceMm < 0 || topClearanceMm < 0)
                return (Status.InvalidInput, empty);

            long requiredHeight = (long)heightMm + topClearanceMm;
            long sides = 2L * sideClearanceMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var matches = new List<(string Id, Orientation Facing)>();
            foreach (var door in doors)
            {
                if (string.IsNullOrWhiteSpace(door.Id) || !ids.Add(door.Id) ||
                    door.WidthMm < 0 || door.HeightMm < 0)
                    return (Status.InvalidInput, empty);

                if (door.HeightMm < requiredHeight) continue;
                if (door.WidthMm >= widthMm + sides)
                    matches.Add((door.Id, Orientation.Straight));
                if (allowRotation && door.WidthMm >= depthMm + sides)
                    matches.Add((door.Id, Orientation.Rotated90));
            }

            matches.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.Id, b.Id);
                return order != 0 ? order : a.Facing.CompareTo(b.Facing);
            });
            return (matches.Count == 0 ? Status.NoFit : Status.Fits, matches.AsReadOnly());
        }
    }
}
