using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackDeck
    {
        public enum Outcome { NoClearance, InvalidData, Oversized, Planned }

        public readonly struct Rack
        {
            public readonly string Id;
            public readonly long MassG, LengthMm;

            public Rack(string id, long massG, long lengthMm)
            {
                Id = id;
                MassG = massG;
                LengthMm = lengthMm;
            }
        }

        public readonly struct Trip
        {
            public readonly string FirstId, LastId;
            public readonly int Count;
            public readonly long UsedG, UsedMm, LimitG, LimitMm;

            internal Trip(string firstId, string lastId, int count,
                long usedG, long usedMm, long limitG, long limitMm)
            {
                FirstId = firstId;
                LastId = lastId;
                Count = count;
                UsedG = usedG;
                UsedMm = usedMm;
                LimitG = limitG;
                LimitMm = limitMm;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyList<Trip> Trips { get; }
            public string BlockingId { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status,
                IReadOnlyList<Trip> trips = null, string blockingId = null)
            {
                Verdict = verdict;
                Status = status;
                Trips = trips ?? Array.Empty<Trip>();
                BlockingId = blockingId;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Rack> racks,
            long limitG, long limitMm, long gapMm)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.NoClearance);
            if (racks == null || limitG <= 0 || limitMm <= 0 || gapMm < 0)
                return new Result(verdict, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string blocker = null;
            foreach (var rack in racks)
            {
                if (string.IsNullOrWhiteSpace(rack.Id) || !ids.Add(rack.Id) ||
                    rack.MassG <= 0 || rack.LengthMm <= 0)
                    return new Result(verdict, Outcome.InvalidData);
                if (blocker == null && (rack.MassG > limitG || rack.LengthMm > limitMm))
                    blocker = rack.Id;
            }
            if (blocker != null)
                return new Result(verdict, Outcome.Oversized, blockingId: blocker);

            // Taking the longest feasible prefix can only shorten the remaining
            // trips of any optimal ordered partition. Removing racks never adds gaps.
            var trips = new List<Trip>();
            int start = 0;
            while (start < racks.Count)
            {
                int end = start;
                long mass = 0, length = 0;
                while (end < racks.Count)
                {
                    var rack = racks[end];
                    long gap = end == start ? 0 : gapMm;
                    // Check remaining space before adding, even for long.MaxValue.
                    if (rack.MassG > limitG - mass || gap > limitMm - length ||
                        rack.LengthMm > limitMm - length - gap)
                        break;
                    mass += rack.MassG;
                    length += gap + rack.LengthMm;
                    end++;
                }
                trips.Add(new Trip(racks[start].Id, racks[end - 1].Id, end - start,
                    mass, length, limitG, limitMm));
                start = end;
            }
            return new Result(verdict, Outcome.Planned, trips.AsReadOnly());
        }
    }
}
