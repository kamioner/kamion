using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeCaseChoice
    {
        public readonly struct Dimensions
        {
            public readonly int LengthMm, WidthMm, HeightMm;

            public Dimensions(int lengthMm, int widthMm, int heightMm)
            {
                LengthMm = lengthMm;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }

            internal bool Positive => LengthMm > 0 && WidthMm > 0 && HeightMm > 0;

            internal bool Contains(Dimensions other) =>
                LengthMm >= other.LengthMm && WidthMm >= other.WidthMm && HeightMm >= other.HeightMm;
        }

        public readonly struct Case
        {
            public readonly string Id;
            public readonly Dimensions Inner, Outer, PaddingPerSide;

            public Case(string id, Dimensions inner, Dimensions outer, Dimensions paddingPerSide)
            {
                Id = id;
                Inner = inner;
                Outer = outer;
                PaddingPerSide = paddingPerSide;
            }

            internal bool Fits(Dimensions pipe) =>
                Inner.LengthMm - 2L * PaddingPerSide.LengthMm >= pipe.LengthMm &&
                Inner.WidthMm - 2L * PaddingPerSide.WidthMm >= pipe.WidthMm &&
                Inner.HeightMm - 2L * PaddingPerSide.HeightMm >= pipe.HeightMm;
        }

        public readonly struct Selection
        {
            public readonly string CaseId;
            public readonly long OuterVolumeMm3;

            internal Selection(string caseId, long outerVolumeMm3)
            {
                CaseId = caseId;
                OuterVolumeMm3 = outerVolumeMm3;
            }
        }

        // Compatible + null means no case fits. Malformed definitions throw even after a match.
        public static (CargoFit.Verdict Status, Selection? Choice) Choose(
            CargoFit.Feature? declared, Dimensions pipe, IReadOnlyList<Case> cases)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (!pipe.Positive) throw new ArgumentOutOfRangeException(nameof(pipe));
            if (cases == null) throw new ArgumentNullException(nameof(cases));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Selection? best = null;
            foreach (var item in cases)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() || !ids.Add(item.Id))
                    throw new ArgumentException("Invalid or duplicate case ID.", nameof(cases));
                if (!item.Inner.Positive || !item.Outer.Contains(item.Inner) ||
                    !item.PaddingPerSide.Contains(default))
                    throw new ArgumentOutOfRangeException(nameof(cases), item.Id, "Invalid case dimensions.");

                var outer = item.Outer;
                long volume = checked((long)outer.LengthMm * outer.WidthMm * outer.HeightMm);
                if (!item.Fits(pipe)) continue;
                if (!best.HasValue || volume < best.Value.OuterVolumeMm3 ||
                    (volume == best.Value.OuterVolumeMm3 && string.CompareOrdinal(item.Id, best.Value.CaseId) < 0))
                    best = new Selection(item.Id, volume);
            }
            return (status, best);
        }
    }
}
