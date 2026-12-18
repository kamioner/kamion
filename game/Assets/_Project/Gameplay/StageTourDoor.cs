using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourDoor
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Infeasible, Success }
        public enum Orientation { Straight, QuarterTurn }

        // Dimensions include the pallet. Side clearance applies independently on each side.
        public static (Outcome Status, IReadOnlyList<(string Id, Orientation Facing)> Matches) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm, int heightMm,
            int sideMm, int topMm, bool allowQuarterTurn,
            IReadOnlyList<(string Id, int WidthMm, int HeightMm)> doors)
        {
            var empty = Array.Empty<(string, Orientation)>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, empty);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, empty);

            if (doors == null || widthMm <= 0 || depthMm <= 0 || heightMm <= 0 ||
                sideMm < 0 || topMm < 0)
                return (Outcome.InvalidData, empty);

            long straight = widthMm + 2L * sideMm;
            long turned = depthMm + 2L * sideMm;
            long requiredHeight = (long)heightMm + topMm;
            if (straight > int.MaxValue || requiredHeight > int.MaxValue ||
                (allowQuarterTurn && turned > int.MaxValue))
                return (Outcome.InvalidData, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var matches = new List<(string Id, Orientation Facing)>();
            foreach (var door in doors)
            {
                if (string.IsNullOrWhiteSpace(door.Id) || !ids.Add(door.Id) ||
                    door.WidthMm <= 0 || door.HeightMm <= 0)
                    return (Outcome.InvalidData, empty);

                if (door.HeightMm < requiredHeight) continue;
                if (door.WidthMm >= straight) matches.Add((door.Id, Orientation.Straight));
                if (allowQuarterTurn && door.WidthMm >= turned)
                    matches.Add((door.Id, Orientation.QuarterTurn));
            }

            if (matches.Count == 0) return (Outcome.Infeasible, empty);
            matches.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.Id, b.Id);
                return order != 0 ? order : a.Facing.CompareTo(b.Facing);
            });
            return (Outcome.Success, matches.AsReadOnly());
        }
    }
}
