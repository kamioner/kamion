using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapDoor
    {
        public enum Outcome { Skipped, InvalidData, Impossible, Feasible }

        [Flags]
        public enum Orientation { None = 0, Original = 1, Rotated90 = 2 }

        public sealed class Entrance
        {
            public string Id { get; }
            public IReadOnlyList<(int WidthMm, int HeightMm)> Openings { get; }

            public Entrance(string id, params (int WidthMm, int HeightMm)[] openings)
            {
                Id = id;
                Openings = openings;
            }
        }

        // Width is transverse to travel. Rotation swaps width and depth only.
        public static (CargoFit.Verdict Verdict, Outcome Status,
            IReadOnlyList<(string Id, Orientation Allowed)> Matches) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm, int heightMm,
            IReadOnlyList<Entrance> entrances)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<(string, Orientation)>();
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.Skipped, empty);

            if (widthMm <= 0 || depthMm <= 0 || heightMm <= 0 ||
                entrances == null || entrances.Count == 0)
                return (verdict, Outcome.InvalidData, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var matches = new List<(string Id, Orientation Allowed)>();
            foreach (var entrance in entrances)
            {
                if (entrance == null || string.IsNullOrWhiteSpace(entrance.Id) ||
                    !ids.Add(entrance.Id) || entrance.Openings == null || entrance.Openings.Count == 0)
                    return (verdict, Outcome.InvalidData, empty);

                var allowed = Orientation.Original | Orientation.Rotated90;
                foreach (var opening in entrance.Openings)
                {
                    // Validate even after a blockage. A later bad measurement invalidates the input.
                    if (opening.WidthMm <= 0 || opening.HeightMm <= 0)
                        return (verdict, Outcome.InvalidData, empty);

                    if (heightMm > opening.HeightMm) allowed = Orientation.None;
                    if (widthMm > opening.WidthMm) allowed &= ~Orientation.Original;
                    if (depthMm > opening.WidthMm) allowed &= ~Orientation.Rotated90;
                }
                if (allowed != Orientation.None) matches.Add((entrance.Id, allowed));
            }

            matches.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (verdict, matches.Count == 0 ? Outcome.Impossible : Outcome.Feasible,
                matches.AsReadOnly());
        }
    }
}
