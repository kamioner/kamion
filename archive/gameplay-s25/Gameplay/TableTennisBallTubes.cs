using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Packs table-tennis ball demand into full tubes per hall and ball class.
    /// Halls never share a tube. Surplus is leftover pieces in the last tube.
    /// </summary>
    public static class TableTennisBallTubes
    {
        public enum Status
        {
            Unknown,
            Incompatible,
            InvalidData,
            Infeasible,
            Packed
        }

        public readonly struct Hall
        {
            public readonly string Id;

            public Hall(string id)
            {
                Id = id;
            }
        }

        public readonly struct BallClass
        {
            public readonly string Id;
            public readonly long TubeCapacity;

            public BallClass(string id, long tubeCapacity)
            {
                Id = id;
                TubeCapacity = tubeCapacity;
            }
        }

        public readonly struct Match
        {
            public readonly string Id, HallId, ClassId;
            public readonly long Minute;
            public readonly long Demand;

            public Match(string id, string hallId, string classId, long minute, long demand)
            {
                Id = id;
                HallId = hallId;
                ClassId = classId;
                Minute = minute;
                Demand = demand;
            }
        }

        public readonly struct Line
        {
            public readonly string HallId, ClassId;
            public readonly long Demand, Tubes, Surplus, FirstMinute;
            public readonly string FirstMatchId;

            internal Line(string hallId, string classId, long demand, long capacity,
                long firstMinute, string firstMatchId)
            {
                HallId = hallId;
                ClassId = classId;
                Demand = demand;
                FirstMinute = firstMinute;
                FirstMatchId = firstMatchId;
                // Avoid demand + capacity - 1 and tubes * capacity at Int64 limits.
                long remainder = demand % capacity;
                Tubes = demand / capacity + (remainder == 0L ? 0L : 1L);
                Surplus = remainder == 0L ? 0L : capacity - remainder;
            }
        }

        public sealed class Result
        {
            public readonly Status State;
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<Line> Lines;
            public readonly long TotalTubes;
            public readonly long TotalSurplus;

            internal Result(Status state, CargoFit.Verdict verdict, List<Line> lines,
                long totalTubes, long totalSurplus)
            {
                State = state;
                Verdict = verdict;
                Lines = lines == null ? Array.Empty<Line>() : lines.AsReadOnly();
                TotalTubes = totalTubes;
                TotalSurplus = totalSurplus;
            }

            public bool HasPlan => State == Status.Packed;
        }

        private sealed class Bucket
        {
            public readonly string HallId, ClassId;
            public long Demand;
            public long FirstMinute;
            public string FirstMatchId;
            public int FirstIndex;

            public Bucket(string hallId, string classId, long firstMinute, string firstMatchId, int firstIndex)
            {
                HallId = hallId;
                ClassId = classId;
                FirstMinute = firstMinute;
                FirstMatchId = firstMatchId;
                FirstIndex = firstIndex;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        private static Result Blocked(CargoFit.Verdict verdict)
        {
            Status state = verdict == CargoFit.Verdict.Incompatible
                ? Status.Incompatible
                : Status.Unknown;
            return new Result(state, verdict, null, 0L, 0L);
        }

        private static Result Invalid(CargoFit.Verdict verdict) =>
            new Result(Status.InvalidData, verdict, null, 0L, 0L);

        /// <summary>
        /// Calls <see cref="CargoFit.Check"/> for pallets before any packing.
        /// Unknown or Incompatible returns the verdict without a plan.
        /// Invalid identifiers, references, ranges or overflow yield
        /// <see cref="Status.InvalidData"/>. Valid demand always packs, so
        /// <see cref="Status.Infeasible"/> is unused: halls cannot share a tube,
        /// and rounding up never fails. Matches keep input order; remaining
        /// ties follow ordinal IDs. Input lists are not mutated.
        /// Time is continuous simulation minutes. Tube capacity is a piece count.
        /// </summary>
        public static Result Plan(
            CargoFit.Feature? declared,
            IReadOnlyList<Hall> halls,
            IReadOnlyList<BallClass> classes,
            IReadOnlyList<Match> matches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return Blocked(fit.Status);

            if (halls == null || classes == null || matches == null)
                return Invalid(fit.Status);

            var hallIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < halls.Count; i++)
            {
                if (!ValidId(halls[i].Id) || !hallIds.Add(halls[i].Id))
                    return Invalid(fit.Status);
            }

            var capacities = new Dictionary<string, long>(StringComparer.Ordinal);
            for (int i = 0; i < classes.Count; i++)
            {
                BallClass item = classes[i];
                if (!ValidId(item.Id) || item.TubeCapacity <= 0L || capacities.ContainsKey(item.Id))
                    return Invalid(fit.Status);
                capacities.Add(item.Id, item.TubeCapacity);
            }

            var matchIds = new HashSet<string>(StringComparer.Ordinal);
            var order = new int[matches.Count];
            for (int i = 0; i < matches.Count; i++)
            {
                Match match = matches[i];
                if (!ValidId(match.Id) || !matchIds.Add(match.Id) ||
                    !ValidId(match.HallId) || !hallIds.Contains(match.HallId) ||
                    !ValidId(match.ClassId) || !capacities.ContainsKey(match.ClassId) ||
                    match.Minute < 0L || match.Demand < 0L)
                    return Invalid(fit.Status);
                order[i] = i;
            }

            Array.Sort(order, (a, b) =>
            {
                int time = matches[a].Minute.CompareTo(matches[b].Minute);
                if (time != 0) return time;
                // Preserve input event order; remaining ties fall back to ordinal ID.
                if (a != b) return a.CompareTo(b);
                return string.CompareOrdinal(matches[a].Id, matches[b].Id);
            });

            var buckets = new Dictionary<(string Hall, string Class), Bucket>();
            var sequence = new List<Bucket>();
            for (int n = 0; n < order.Length; n++)
            {
                int index = order[n];
                Match match = matches[index];
                var key = (match.HallId, match.ClassId);
                if (!buckets.TryGetValue(key, out Bucket bucket))
                {
                    bucket = new Bucket(match.HallId, match.ClassId, match.Minute, match.Id, n);
                    buckets.Add(key, bucket);
                    sequence.Add(bucket);
                }

                if (match.Demand > long.MaxValue - bucket.Demand)
                    return Invalid(fit.Status);
                bucket.Demand += match.Demand;
            }

            sequence.Sort((a, b) =>
            {
                int time = a.FirstMinute.CompareTo(b.FirstMinute);
                if (time != 0) return time;
                int eventOrder = a.FirstIndex.CompareTo(b.FirstIndex);
                if (eventOrder != 0) return eventOrder;
                int matchId = string.CompareOrdinal(a.FirstMatchId, b.FirstMatchId);
                if (matchId != 0) return matchId;
                int hall = string.CompareOrdinal(a.HallId, b.HallId);
                return hall != 0 ? hall : string.CompareOrdinal(a.ClassId, b.ClassId);
            });

            var lines = new List<Line>(sequence.Count);
            long totalTubes = 0L;
            long totalSurplus = 0L;
            try
            {
                checked
                {
                    for (int i = 0; i < sequence.Count; i++)
                    {
                        Bucket bucket = sequence[i];
                        var line = new Line(bucket.HallId, bucket.ClassId, bucket.Demand,
                            capacities[bucket.ClassId], bucket.FirstMinute, bucket.FirstMatchId);
                        lines.Add(line);
                        totalTubes += line.Tubes;
                        totalSurplus += line.Surplus;
                    }
                }
            }
            catch (OverflowException)
            {
                return Invalid(fit.Status);
            }

            return new Result(Status.Packed, fit.Status, lines, totalTubes, totalSurplus);
        }
    }
}
