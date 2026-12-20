using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChillHandoverDelta
    {
        public enum Verdict
        {
            Unknown, Incompatible, InvalidInput, MissingPair, GapExceeded, Mismatch, Match
        }

        public readonly struct Reading
        {
            public readonly long Second;
            public readonly long ValidUntilExclusive;
            public readonly int TenthsC;

            public Reading(long second, long validUntilExclusive, int tenthsC)
            {
                Second = second;
                ValidUntilExclusive = validUntilExclusive;
                TenthsC = tenthsC;
            }
        }

        public readonly struct Result
        {
            public readonly Verdict Status;
            public readonly Reading? Sender;
            public readonly Reading? Receiver;
            public readonly long? GapSeconds;
            public readonly long? DeltaTenthsC;

            internal Result(Verdict status, Reading? sender = null, Reading? receiver = null,
                long? gapSeconds = null, long? deltaTenthsC = null)
            {
                Status = status;
                Sender = sender;
                Receiver = receiver;
                GapSeconds = gapSeconds;
                DeltaTenthsC = deltaTenthsC;
            }
        }

        public static Result Check(CargoFit.Feature? declared, long handoverSecond,
            long maxGapSeconds, int toleranceTenthsC,
            IReadOnlyList<Reading> sender, IReadOnlyList<Reading> receiver)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Verdict.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(Verdict.Unknown);

            if (handoverSecond < 0 || maxGapSeconds < 0 || toleranceTenthsC < 0 ||
                !TryLatest(sender, handoverSecond, out var a) ||
                !TryLatest(receiver, handoverSecond, out var b))
                return new Result(Verdict.InvalidInput);

            if (!a.HasValue || !b.HasValue)
                return new Result(Verdict.MissingPair, a, b);

            // Nonnegative timestamps keep the difference within Int64.
            long gap = Math.Abs(a.Value.Second - b.Value.Second);
            if (gap > maxGapSeconds)
                return new Result(Verdict.GapExceeded, a, b, gap);

            long delta = Math.Abs((long)a.Value.TenthsC - b.Value.TenthsC);
            return new Result(delta <= toleranceTenthsC ? Verdict.Match : Verdict.Mismatch,
                a, b, gap, delta);
        }

        private static bool TryLatest(IReadOnlyList<Reading> readings, long at, out Reading? latest)
        {
            latest = null;
            if (readings == null) return false;

            bool conflict = false;
            for (int i = 0; i < readings.Count; i++)
            {
                Reading r = readings[i];
                if (r.Second < 0 || r.ValidUntilExclusive <= r.Second) return false;
                if (r.Second > at || at >= r.ValidUntilExclusive) continue;

                if (!latest.HasValue || r.Second > latest.Value.Second)
                {
                    latest = r;
                    conflict = false;
                }
                else if (r.Second == latest.Value.Second)
                {
                    // Only a conflict at the latest valid instant prevents a decision.
                    if (r.TenthsC != latest.Value.TenthsC) conflict = true;
                    if (r.ValidUntilExclusive > latest.Value.ValidUntilExclusive) latest = r;
                }
            }
            return !conflict;
        }
    }
}
