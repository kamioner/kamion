using System;

namespace Game.Gameplay
{
    public static class FencingCovers
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public sealed class Plan
        {
            public int StripCount { get; }
            public int RollCount { get; }

            private readonly int fullRollRemainderMm;
            private readonly int lastRollRemainderMm;

            internal Plan(int strips, int lengthMm, int rollLengthMm)
            {
                StripCount = strips;
                int capacity = rollLengthMm / lengthMm;
                RollCount = 1 + (strips - 1) / capacity;
                int lastStrips = 1 + (strips - 1) % capacity;
                fullRollRemainderMm = rollLengthMm % lengthMm;
                lastRollRemainderMm = rollLengthMm - lastStrips * lengthMm;
            }

            // Indeksy od zera. Ka?d? rolk? poza ostatni? tniemy do pe?nej pojemno?ci.
            public int RemainderMm(int rollIndex)
            {
                if (rollIndex < 0 || rollIndex >= RollCount)
                    throw new ArgumentOutOfRangeException(nameof(rollIndex));
                return rollIndex == RollCount - 1 ? lastRollRemainderMm : fullRollRemainderMm;
            }
        }

        public static (Status Status, Plan Result) Calculate(CargoFit.Feature? declared,
            int widthMm, int stripWidthMm, int overlapMm, int lengthMm, int rollLengthMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (widthMm <= 0 || stripWidthMm <= 0 || overlapMm < 0 ||
                overlapMm >= stripWidthMm || lengthMm <= 0 || rollLengthMm <= 0)
                return (Status.InvalidInput, null);
            if (rollLengthMm < lengthMm) return (Status.NoSolution, null);

            // Pierwszy pas kryje ca?? swoj? szeroko??. Zaokr?glamy w g?r? bez dodawania do wymiaru.
            int strips = 1;
            if (widthMm > stripWidthMm)
                strips += 1 + (widthMm - stripWidthMm - 1) / (stripWidthMm - overlapMm);
            return (Status.Success, new Plan(strips, lengthMm, rollLengthMm));
        }
    }
}
