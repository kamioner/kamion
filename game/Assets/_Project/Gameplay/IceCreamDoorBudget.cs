using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamDoorBudget
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        // All endpoints are whole minutes from the same epoch, end exclusive.
        public readonly struct Opening
        {
            public readonly string DoorId;
            public readonly int Start;
            public readonly int End;

            public Opening(string doorId, int start, int end)
            {
                DoorId = doorId;
                Start = start;
                End = end;
            }
        }

        public static (Outcome Status, long OpenMinutes, long ExcessMinutes) Calculate(
            CargoFit.Feature? declared, int stopStart, int stopEnd, long limitMinutes,
            IReadOnlyList<Opening> openings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, 0, 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, 0, 0);

            if (stopEnd < stopStart || limitMinutes < 0 || openings == null)
                return (Outcome.InvalidInput, 0, 0);

            var clipped = new List<Opening>();
            foreach (var opening in openings)
            {
                if (string.IsNullOrWhiteSpace(opening.DoorId) || opening.End < opening.Start)
                    return (Outcome.InvalidInput, 0, 0);

                int start = Math.Max(stopStart, opening.Start);
                int end = Math.Min(stopEnd, opening.End);
                if (start < end)
                    clipped.Add(new Opening(opening.DoorId, start, end));
            }

            // No positive opening overlaps the stop.
            if (clipped.Count == 0)
                return (Outcome.NoSolution, 0, 0);

            clipped.Sort((a, b) => a.Start != b.Start
                ? a.Start.CompareTo(b.Start)
                : string.CompareOrdinal(a.DoorId, b.DoorId));

            // Only count the uncovered tail. The union fits in the widened stop span.
            int coveredUntil = stopStart;
            long total = 0;
            foreach (var opening in clipped)
            {
                if (opening.End <= coveredUntil)
                    continue;

                total += (long)opening.End - Math.Max(coveredUntil, opening.Start);
                coveredUntil = opening.End;
            }

            return (Outcome.Success, total, Math.Max(0L, total - limitMinutes));
        }
    }
}
