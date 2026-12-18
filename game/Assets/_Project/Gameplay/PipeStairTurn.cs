using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeStairTurn
    {
        public enum Kind { Straight, SquareLanding }
        public enum Outcome { InvalidData, Clear, Blocked }

        public readonly struct Section
        {
            public readonly string Id;
            public readonly Kind Type;
            public readonly int ClearanceMm; // Corridor width or square side.

            public Section(string id, Kind type, int clearanceMm)
            {
                Id = id;
                Type = type;
                ClearanceMm = clearanceMm;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string FirstObstacleId;

            internal Result(Outcome status, string firstObstacleId = null)
            {
                Status = status;
                FirstObstacleId = firstObstacleId;
            }
        }

        public static (CargoFit.Verdict Fit, Result? Operation) Check(
            CargoFit.Feature? declared, int widthMm, int lengthMm, IReadOnlyList<Section> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null);

            if (widthMm <= 0 || lengthMm <= 0 || route == null || route.Count == 0)
                return (fit, new Result(Outcome.InvalidData));

            // Even two squared positive Int32 maxima fit in Int64.
            long widthSquared = Square(widthMm);
            long diagonalSquared = checked(widthSquared + Square(lengthMm));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            string first = null;
            foreach (var section in route)
            {
                if (string.IsNullOrWhiteSpace(section.Id) || section.Id.Trim() != section.Id ||
                    !ids.Add(section.Id) || section.ClearanceMm <= 0 ||
                    (section.Type != Kind.Straight && section.Type != Kind.SquareLanding))
                    return (fit, new Result(Outcome.InvalidData));

                long required = section.Type == Kind.Straight ? widthSquared : diagonalSquared;
                if (first == null && Square(section.ClearanceMm) < required)
                    first = section.Id;
            }

            return (fit, new Result(first == null ? Outcome.Clear : Outcome.Blocked, first));
        }

        private static long Square(int mm) => checked((long)mm * mm);
    }
}
