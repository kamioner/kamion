using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkBoards
    {
        public enum Status { Unknown, Incompatible, InvalidData, Impossible, Planned }

        public readonly struct Gate
        {
            public readonly string Id;
            public readonly int StartMm, WidthMm;

            public Gate(string id, int startMm, int widthMm)
            {
                Id = id;
                StartMm = startMm;
                WidthMm = widthMm;
            }
        }

        public readonly struct Side
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly IReadOnlyList<Gate> Gates;

            public Side(string id, int lengthMm, params Gate[] gates)
            {
                Id = id;
                LengthMm = lengthMm;
                Gates = gates;
            }
        }

        public readonly struct Segment
        {
            public readonly string SideId;
            public readonly int StartMm, EndMm, ShortCount, LongCount;

            internal Segment(string sideId, int start, int end, int shorts, int longs)
            {
                SideId = sideId;
                StartMm = start;
                EndMm = end;
                ShortCount = shorts;
                LongCount = longs;
            }
        }

        public sealed class Result
        {
            public Status Status { get; }
            public IReadOnlyList<Segment> Segments { get; }
            public long TotalCount { get; }

            internal Result(Status status, List<Segment> segments = null)
            {
                Status = status;
                Segments = segments == null ? (IReadOnlyList<Segment>)Array.Empty<Segment>() : segments.AsReadOnly();
                foreach (var segment in Segments)
                    TotalCount = checked(TotalCount + segment.ShortCount + segment.LongCount);
            }
        }

        // Gate IDs are unique across the rink. Output follows ordinal side ID, then position.
        public static Result Plan(CargoFit.Feature? declared, int firstMm, int secondMm, params Side[] sides)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (firstMm <= 0 || secondMm <= 0 || firstMm == secondMm || sides == null || sides.Length == 0)
                return new Result(Status.InvalidData);

            int small = Math.Min(firstMm, secondMm);
            int large = Math.Max(firstMm, secondMm);
            var ordered = (Side[])sides.Clone();
            Array.Sort(ordered, (a, b) => string.CompareOrdinal(a.Id, b.Id));
            var gateIds = new HashSet<string>(StringComparer.Ordinal);
            var segments = new List<Segment>();
            string previous = null;
            bool possible = true;
            foreach (var side in ordered)
            {
                if (string.IsNullOrWhiteSpace(side.Id) || side.Id == previous ||
                    side.LengthMm <= 0 || side.Gates == null)
                    return new Result(Status.InvalidData);
                previous = side.Id;
                var gates = new List<Gate>(side.Gates);
                gates.Sort((a, b) => a.StartMm.CompareTo(b.StartMm));
                int cursor = 0;
                foreach (var gate in gates)
                {
                    if (string.IsNullOrWhiteSpace(gate.Id) || !gateIds.Add(gate.Id) ||
                        gate.StartMm < cursor || gate.WidthMm <= 0 || gate.StartMm > side.LengthMm - gate.WidthMm)
                        return new Result(Status.InvalidData);
                    possible &= Fill(side.Id, cursor, gate.StartMm, small, large, segments);
                    cursor = gate.StartMm + gate.WidthMm;
                }
                // Continue validation even after a gap proves impossible.
                possible &= Fill(side.Id, cursor, side.LengthMm, small, large, segments);
            }
            return possible ? new Result(Status.Planned, segments) : new Result(Status.Impossible);
        }

        private static bool Fill(string id, int start, int end, int small, int large, List<Segment> segments)
        {
            int length = end - start;
            if (length == 0) return true;

            // Extended Euclid: coefficient * small == gcd (mod large).
            // Products of two positive Int32 dimensions fit in Int64.
            long gcd = small, remainder = large, coefficient = 1, next = 0;
            while (remainder != 0)
            {
                long quotient = gcd / remainder;
                (gcd, remainder) = (remainder, gcd % remainder);
                (coefficient, next) = (next, coefficient - quotient * next);
            }
            if (length % gcd != 0) return false;

            // The least nonnegative short count maximizes long boards and minimizes total pieces.
            long period = large / gcd;
            long shorts = (coefficient * (length / gcd) % period + period) % period;
            long rest = length - shorts * small;
            if (rest < 0) return false;
            segments.Add(new Segment(id, start, end, (int)shorts, (int)(rest / large)));
            return true;
        }
    }
}
