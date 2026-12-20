using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CableReelPairMatch
    {
        public enum Status { Unknown, Incompatible, InvalidData, NoMatch, Matched }

        public readonly struct Reel
        {
            public readonly string Id, TypeId, BatchId;
            public readonly int LengthM;

            public Reel(string id, string typeId, string batchId, int lengthM)
            {
                Id = id;
                TypeId = typeId;
                BatchId = batchId;
                LengthM = lengthM;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string FirstId, SecondId;
            public readonly int DifferenceM;
            public readonly long TotalSurplusM;

            internal Result(Status state, string firstId = null, string secondId = null,
                int differenceM = 0, long totalSurplusM = 0)
            {
                State = state;
                FirstId = firstId;
                SecondId = secondId;
                DifferenceM = differenceM;
                TotalSurplusM = totalSurplusM;
            }
        }

        public static Result Find(CargoFit.Feature? declared, int routeM, IReadOnlyList<Reel> reels)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (routeM <= 0 || reels == null) return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Reel>();
            foreach (var reel in reels)
            {
                if (string.IsNullOrWhiteSpace(reel.Id) || string.IsNullOrWhiteSpace(reel.TypeId) ||
                    string.IsNullOrWhiteSpace(reel.BatchId) || reel.LengthM <= 0 || !ids.Add(reel.Id))
                    return new Result(Status.InvalidData);
                if (reel.LengthM >= routeM) eligible.Add(reel);
            }

            var best = new Result(Status.NoMatch);
            // Within a batch the minimum gap occurs between neighbours. For equal
            // lengths, ordering by ID puts the smallest two IDs next to each other.
            foreach (var group in eligible.GroupBy(r => (r.TypeId, r.BatchId)))
            {
                Reel? previous = null;
                foreach (var reel in group.OrderBy(r => r.LengthM).ThenBy(r => r.Id, StringComparer.Ordinal))
                {
                    if (previous.HasValue)
                    {
                        var a = previous.Value;
                        var b = reel;
                        int gap = checked(b.LengthM - a.LengthM);
                        long surplus = checked((long)a.LengthM + b.LengthM - 2L * routeM);
                        if (string.CompareOrdinal(a.Id, b.Id) > 0) (a, b) = (b, a);
                        var candidate = new Result(Status.Matched, a.Id, b.Id, gap, surplus);
                        if (IsBetter(candidate, best)) best = candidate;
                    }
                    previous = reel;
                }
            }
            return best;
        }

        private static bool IsBetter(Result candidate, Result best)
        {
            if (best.State != Status.Matched) return true;
            if (candidate.DifferenceM != best.DifferenceM) return candidate.DifferenceM < best.DifferenceM;
            if (candidate.TotalSurplusM != best.TotalSurplusM) return candidate.TotalSurplusM < best.TotalSurplusM;
            int first = string.CompareOrdinal(candidate.FirstId, best.FirstId);
            return first != 0 ? first < 0 : string.CompareOrdinal(candidate.SecondId, best.SecondId) < 0;
        }
    }
}
