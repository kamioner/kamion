using System;

namespace Game.Gameplay
{
    public static class CinemaStack
    {
        [Flags]
        public enum Limit { None = 0, Height = 1, Gross = 2 }

        public readonly struct Result
        {
            public readonly string Id;
            public readonly long Count;
            public readonly long HeightMm;
            public readonly long GrossG;
            public readonly Limit NextBlockedBy;
            public bool Feasible => Count > 0;

            internal Result(string id, long count, long heightMm, long grossG, Limit nextBlockedBy)
            {
                Id = id;
                Count = count;
                HeightMm = heightMm;
                GrossG = grossG;
                NextBlockedBy = nextBlockedBy;
            }
        }

        // A blocked course has no result. Zero chairs reports the empty pallet
        // and the limits that prevent loading even the first chair.
        public static (CargoFit.Verdict Status, Result? Stack) Calculate(
            CargoFit.Feature? declared, string id, long firstHeightMm, long incrementMm,
            long tareG, long chairG, long palletHeightMm, long maxGrossG, long maxHeightMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank, trimmed stack ID.", nameof(id));
            Positive(firstHeightMm, nameof(firstHeightMm));
            Positive(incrementMm, nameof(incrementMm));
            Positive(tareG, nameof(tareG));
            Positive(chairG, nameof(chairG));
            Positive(palletHeightMm, nameof(palletHeightMm));
            Positive(maxGrossG, nameof(maxGrossG));
            Positive(maxHeightMm, nameof(maxHeightMm));

            // Subtract before dividing. Even a hypothetical next chair may exceed Int64.
            long space = maxHeightMm - palletHeightMm;
            long byHeight = space < firstHeightMm ? 0 : 1 + (space - firstHeightMm) / incrementMm;
            long byGross = Math.Max(0L, maxGrossG - tareG) / chairG;
            long count = Math.Min(byHeight, byGross);
            Limit blocked = Limit.None;
            if (count == byHeight) blocked |= Limit.Height;
            if (count == byGross) blocked |= Limit.Gross;

            checked
            {
                long height = count == 0 ? palletHeightMm
                    : palletHeightMm + firstHeightMm + (count - 1) * incrementMm;
                return (fit.Status, new Result(id, count, height, tareG + count * chairG, blocked));
            }
        }

        private static void Positive(long value, string name)
        {
            if (value <= 0) throw new ArgumentOutOfRangeException(name);
        }
    }
}
