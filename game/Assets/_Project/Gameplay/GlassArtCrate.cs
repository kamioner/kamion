using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtCrate
    {
        public readonly struct Box
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm, DepthMm;

            public Box(string id, int widthMm, int heightMm, int depthMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                DepthMm = depthMm;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) &&
                WidthMm > 0 && HeightMm > 0 && DepthMm > 0;
        }

        public enum Outcome { InvalidData, NoFit, Selected }

        // Panel dimensions are bare. Crate dimensions are internal.
        public static (CargoFit.Verdict Verdict, Outcome? Status, string CrateId, bool? Rotated)
            Choose(CargoFit.Feature? declared, Box panel, int paddingMm, bool allowRotation,
                IReadOnlyList<Box> crates)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null, null);
            if (!panel.Valid || paddingMm < 0 || crates == null)
                return (verdict, Outcome.InvalidData, null, null);

            long extra = 2L * paddingMm;
            long width = panel.WidthMm + extra;
            long height = panel.HeightMm + extra;
            long depth = panel.DepthMm + extra;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            bool bestRotated = false;
            decimal bestVolume = decimal.MaxValue;

            for (int i = 0; i < crates.Count; i++)
            {
                Box crate = crates[i];
                if (!crate.Valid || !ids.Add(crate.Id))
                    return (verdict, Outcome.InvalidData, null, null);
                if (depth > crate.DepthMm) continue;

                bool rotated = width > crate.WidthMm || height > crate.HeightMm;
                if (rotated && (!allowRotation || height > crate.WidthMm || width > crate.HeightMm))
                    continue;

                // Three positive Int32 dimensions require up to 93 bits, exact in decimal.
                decimal volume = (decimal)crate.WidthMm * crate.HeightMm * crate.DepthMm;
                if (volume > bestVolume) continue;
                if (volume == bestVolume && (rotated != bestRotated
                    ? rotated : string.CompareOrdinal(crate.Id, bestId) >= 0))
                    continue;

                bestVolume = volume;
                bestId = crate.Id;
                bestRotated = rotated;
            }

            if (bestId == null) return (verdict, Outcome.NoFit, null, null);
            return (verdict, Outcome.Selected, bestId, bestRotated);
        }
    }
}
