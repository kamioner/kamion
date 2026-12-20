using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageWaveDrop
    {
        public enum Outcome { NotPlanned, InvalidData, InsufficientTime, Feasible }

        public readonly struct Group
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly IReadOnlyList<long> SectorMinutes;

            public Group(string id, long startMinute, IReadOnlyList<long> sectorMinutes)
            {
                Id = id;
                StartMinute = startMinute;
                SectorMinutes = sectorMinutes;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly string LimitingGroupId;
            public readonly long? LatestUnloadStartMinute;

            internal Result(CargoFit.Verdict fit, Outcome status, string id = null, long? deadline = null)
            {
                Fit = fit;
                Status = status;
                LimitingGroupId = id;
                LatestUnloadStartMinute = deadline;
            }
        }

        // Absolute simulation minutes. A negative deadline records the shortfall.
        public static Result Calculate(CargoFit.Feature? declared, IReadOnlyList<Group> groups,
            long setupMinutes, long unloadMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotPlanned);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (groups == null || groups.Count == 0 || setupMinutes < 0 || unloadMinutes < 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string limitingId = null;
            long earliest = long.MaxValue;
            try
            {
                checked
                {
                    foreach (var group in groups)
                    {
                        if (string.IsNullOrWhiteSpace(group.Id) || !ids.Add(group.Id) ||
                            group.StartMinute < 0 || group.SectorMinutes == null || group.SectorMinutes.Count == 0)
                            return invalid;

                        long arrival = group.StartMinute;
                        foreach (long duration in group.SectorMinutes)
                        {
                            if (duration < 0) return invalid;
                            arrival += duration;
                        }

                        if (limitingId == null || arrival < earliest ||
                            (arrival == earliest && string.CompareOrdinal(group.Id, limitingId) < 0))
                        {
                            earliest = arrival;
                            limitingId = group.Id;
                        }
                    }

                    long deadline = earliest - setupMinutes - unloadMinutes;
                    return new Result(fit, deadline < 0 ? Outcome.InsufficientTime : Outcome.Feasible,
                        limitingId, deadline);
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }
        }
    }
}
