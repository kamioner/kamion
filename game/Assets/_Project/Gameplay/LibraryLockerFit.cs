using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryLockerFit
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, NoFit, Found }

        public readonly struct Size
        {
            public readonly int WidthMm, DepthMm, HeightMm;

            public Size(int widthMm, int depthMm, int heightMm)
            {
                WidthMm = widthMm;
                DepthMm = depthMm;
                HeightMm = heightMm;
            }

            // Positive dimensions only. The product of two positive ints fits in long.
            internal bool TryVolume(out long volumeMm3)
            {
                volumeMm3 = 0;
                if (WidthMm <= 0 || DepthMm <= 0 || HeightMm <= 0) return false;
                long area = (long)WidthMm * DepthMm;
                if (area > long.MaxValue / HeightMm) return false;
                volumeMm3 = area * HeightMm;
                return true;
            }
        }

        public readonly struct Locker
        {
            public readonly string Id;
            public readonly Size Interior;
            public readonly bool IsFree;

            public Locker(string id, Size interior, bool isFree)
            {
                Id = id;
                Interior = interior;
                IsFree = isFree;
            }
        }

        public static (Outcome Status, string LockerId, bool RequiresRotation) Select(
            CargoFit.Feature? declared, Size crate, IReadOnlyList<Locker> lockers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, false);
            if (verdict == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null, false);
            if (lockers == null || !crate.TryVolume(out _)) return (Outcome.InvalidData, null, false);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestVolume = 0;
            bool rotate = false;
            foreach (var locker in lockers)
            {
                var space = locker.Interior;
                if (string.IsNullOrWhiteSpace(locker.Id) || !ids.Add(locker.Id) ||
                    !space.TryVolume(out long volume))
                    return (Outcome.InvalidData, null, false);

                if (!locker.IsFree || crate.HeightMm > space.HeightMm) continue;
                bool straight = crate.WidthMm <= space.WidthMm && crate.DepthMm <= space.DepthMm;
                if (!straight && (crate.DepthMm > space.WidthMm || crate.WidthMm > space.DepthMm))
                    continue;

                if (bestId != null && (volume > bestVolume ||
                    (volume == bestVolume && string.CompareOrdinal(locker.Id, bestId) >= 0)))
                    continue;

                bestId = locker.Id;
                bestVolume = volume;
                rotate = !straight;
            }

            return bestId == null ? (Outcome.NoFit, null, false) : (Outcome.Found, bestId, rotate);
        }
    }
}
