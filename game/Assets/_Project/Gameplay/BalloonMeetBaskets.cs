using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BalloonMeetBaskets
    {
        public readonly struct Platform
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int LengthMm;
            public readonly bool Occupied;

            public Platform(string id, int widthMm, int lengthMm, bool occupied)
            {
                Id = id;
                WidthMm = widthMm;
                LengthMm = lengthMm;
                Occupied = occupied;
            }
        }

        public enum Outcome { InvalidData, NoSpace, Selected }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string PlatformId;
            public readonly bool Rotated;

            internal Result(Outcome status, string platformId = null, bool rotated = false)
            {
                Status = status;
                PlatformId = platformId;
                Rotated = rotated;
            }
        }

        public static (CargoFit.Verdict Verdict, Result? Selection) Select(
            CargoFit.Feature? declared, int widthMm, int lengthMm, int clearanceMm,
            IReadOnlyList<Platform> platforms)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (widthMm <= 0 || lengthMm <= 0 || clearanceMm < 0 || platforms == null)
                return (verdict, new Result(Outcome.InvalidData));

            // Both the padded dimensions and the product of two positive Int32s fit Int64.
            long width = widthMm + 2L * clearanceMm;
            long length = lengthMm + 2L * clearanceMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long bestArea = long.MaxValue;
            var best = new Result(Outcome.NoSpace);
            foreach (var platform in platforms)
            {
                if (string.IsNullOrWhiteSpace(platform.Id) || platform.Id.Trim() != platform.Id ||
                    !ids.Add(platform.Id) || platform.WidthMm <= 0 || platform.LengthMm <= 0)
                    return (verdict, new Result(Outcome.InvalidData));

                if (platform.Occupied) continue;
                bool straight = width <= platform.WidthMm && length <= platform.LengthMm;
                if (!straight && (length > platform.WidthMm || width > platform.LengthMm))
                    continue;

                long area = (long)platform.WidthMm * platform.LengthMm;
                if (area < bestArea || (area == bestArea &&
                    string.CompareOrdinal(platform.Id, best.PlatformId) < 0))
                {
                    bestArea = area;
                    best = new Result(Outcome.Selected, platform.Id, !straight);
                }
            }

            return (verdict, best);
        }
    }
}
