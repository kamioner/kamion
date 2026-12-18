using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BilliardClothCuts
    {
        public readonly struct Table
        {
            public readonly string Id;
            public readonly long WidthMm, LengthMm;

            public Table(string id, long widthMm, long lengthMm)
            {
                Id = id;
                WidthMm = widthMm;
                LengthMm = lengthMm;
            }
        }

        // Full roll width, measured from the beginning of the roll in [StartMm, EndMm).
        public readonly struct Strip
        {
            public readonly string TableId;
            public readonly long StartMm, EndMm;

            internal Strip(string tableId, long startMm, long endMm)
            {
                TableId = tableId;
                StartMm = startMm;
                EndMm = endMm;
            }
        }

        public enum Outcome { Blocked, InvalidInput, Complete, TooNarrow, TooShort }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly long RemainingMm;
            public readonly IReadOnlyList<Strip> Strips;
            public readonly string FirstUncutId;

            internal Result(CargoFit.Verdict verdict, Outcome status, long remainingMm,
                List<Strip> strips = null, string firstUncutId = null)
            {
                Verdict = verdict;
                Status = status;
                RemainingMm = remainingMm;
                Strips = strips == null ? Array.Empty<Strip>() : strips.AsReadOnly();
                FirstUncutId = firstUncutId;
            }
        }

        // An empty roll (zero length) is valid. Validate all orders before cutting any strip.
        public static Result Plan(CargoFit.Feature? declared, long rollWidthMm, long rollLengthMm,
            long allowanceMm, IReadOnlyList<Table> tables)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.Blocked, rollLengthMm);

            if (rollWidthMm <= 0 || rollLengthMm < 0 || allowanceMm < 0 ||
                allowanceMm > long.MaxValue / 2 || tables == null)
                return new Result(verdict, Outcome.InvalidInput, rollLengthMm);

            long extra = allowanceMm * 2;
            long maxDimension = long.MaxValue - extra;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var table in tables)
            {
                if (string.IsNullOrWhiteSpace(table.Id) || !ids.Add(table.Id) ||
                    table.WidthMm <= 0 || table.WidthMm > maxDimension ||
                    table.LengthMm <= 0 || table.LengthMm > maxDimension)
                    return new Result(verdict, Outcome.InvalidInput, rollLengthMm);
            }

            var strips = new List<Strip>();
            long position = 0;
            foreach (var table in tables)
            {
                long remaining = rollLengthMm - position;
                if (table.WidthMm + extra > rollWidthMm)
                    return new Result(verdict, Outcome.TooNarrow, remaining, strips, table.Id);

                long length = table.LengthMm + extra;
                if (length > remaining)
                    return new Result(verdict, Outcome.TooShort, remaining, strips, table.Id);

                strips.Add(new Strip(table.Id, position, position + length));
                position += length;
            }
            return new Result(verdict, Outcome.Complete, rollLengthMm - position, strips);
        }
    }
}
