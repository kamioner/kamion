using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaScreen
    {
        public enum Outcome { InvalidData, NoFit, Selected }

        public readonly struct Screen
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int HeightMm;
            public long AreaMm2 => (long)WidthMm * HeightMm;

            public Screen(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        // A blocked delivery has no operation outcome. Only Selected carries a screen.
        public static (CargoFit.Verdict Verdict, Outcome? Status, Screen? Selected) Select(
            CargoFit.Feature? declared, int mountWidthMm, int mountHeightMm,
            int filmWidth, int filmHeight, IReadOnlyList<Screen> screens)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (mountWidthMm <= 0 || mountHeightMm <= 0 || filmWidth <= 0 ||
                filmHeight <= 0 || screens == null)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Screen? best = null;
            foreach (var screen in screens)
            {
                if (string.IsNullOrWhiteSpace(screen.Id) || screen.Id.Trim() != screen.Id ||
                    !ids.Add(screen.Id) || screen.WidthMm <= 0 || screen.HeightMm <= 0)
                    return (verdict, Outcome.InvalidData, null);

                // Products of two positive Int32 values fit in Int64.
                if (screen.WidthMm > mountWidthMm || screen.HeightMm > mountHeightMm ||
                    (long)screen.WidthMm * filmHeight != (long)screen.HeightMm * filmWidth)
                    continue;

                if (!best.HasValue || screen.AreaMm2 > best.Value.AreaMm2 ||
                    (screen.AreaMm2 == best.Value.AreaMm2 &&
                     string.CompareOrdinal(screen.Id, best.Value.Id) < 0))
                    best = screen;
            }

            return (verdict, best.HasValue ? Outcome.Selected : Outcome.NoFit, best);
        }
    }
}
