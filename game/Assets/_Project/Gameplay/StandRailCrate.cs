using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandRailCrate
    {
        public enum Outcome { Selected, NoFit, InvalidData }
        public enum Orientation { Unrotated, Rotated90 }

        public readonly struct Dimensions
        {
            public readonly int LengthMm, WidthMm, HeightMm;

            public Dimensions(int lengthMm, int widthMm, int heightMm)
            {
                LengthMm = lengthMm;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }

            internal bool Valid => LengthMm > 0 && WidthMm > 0 && HeightMm > 0;
        }

        public readonly struct Crate
        {
            public readonly string Id;
            public readonly Dimensions Interior;
            public readonly long MaxNetGrams;

            public Crate(string id, Dimensions interior, long maxNetGrams)
            {
                Id = id;
                Interior = interior;
                MaxNetGrams = maxNetGrams;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string CrateId;
            public readonly Orientation? Placement;

            internal Result(Outcome status, string crateId = null, Orientation? placement = null)
            {
                Status = status;
                CrateId = crateId;
                Placement = placement;
            }
        }

        // Required spans use Int32 mm and interior volumes use Int64 mm³.
        public static (CargoFit.Verdict Verdict, Result? Operation) Select(
            CargoFit.Feature? declared, Dimensions bundle, long netGrams,
            int clearanceMm, IReadOnlyList<Crate> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            var invalid = new Result(Outcome.InvalidData);
            if (!bundle.Valid || netGrams <= 0 || clearanceMm < 0 || crates == null)
                return (verdict, invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Outcome.NoFit);
            long bestVolume = 0;
            try
            {
                int padding = checked(2 * clearanceMm);
                int length = checked(bundle.LengthMm + padding);
                int width = checked(bundle.WidthMm + padding);
                int height = checked(bundle.HeightMm + padding);

                foreach (var crate in crates)
                {
                    var box = crate.Interior;
                    if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) ||
                        !box.Valid || crate.MaxNetGrams <= 0)
                        return (verdict, invalid);

                    long volume = checked((long)box.LengthMm * box.WidthMm * box.HeightMm);
                    if (netGrams > crate.MaxNetGrams || height > box.HeightMm)
                        continue;

                    bool straight = length <= box.LengthMm && width <= box.WidthMm;
                    if (!straight && (width > box.LengthMm || length > box.WidthMm))
                        continue;

                    if (best.Status == Outcome.Selected && (volume > bestVolume ||
                        (volume == bestVolume && string.CompareOrdinal(crate.Id, best.CrateId) >= 0)))
                        continue;

                    bestVolume = volume;
                    best = new Result(Outcome.Selected, crate.Id,
                        straight ? Orientation.Unrotated : Orientation.Rotated90);
                }
            }
            catch (OverflowException)
            {
                return (verdict, invalid);
            }
            return (verdict, best);
        }
    }
}
