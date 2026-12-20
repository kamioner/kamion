using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourRepair
    {
        public enum Outcome { Unknown, Incompatible, InvalidData, Infeasible, Success }

        // All times are whole minutes from one epoch. Slots are [Start, End).
        public static (Outcome Status, IReadOnlyList<(string Id, long Start, long End)> Schedule,
            IReadOnlyList<string> DeferredIds) Plan(CargoFit.Feature? declared, long now,
            long departure, IReadOnlyList<(string Id, long Minutes)> repairs)
        {
            var schedule = new List<(string Id, long Start, long End)>();
            var deferred = new List<string>();
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, schedule, deferred);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, schedule, deferred);

            if (now < 0 || departure < now || repairs == null)
                return (Outcome.InvalidData, schedule, deferred);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var jobs = new List<(string Id, long Minutes)>(repairs.Count);
            foreach (var job in repairs)
            {
                if (string.IsNullOrWhiteSpace(job.Id) || !ids.Add(job.Id) || job.Minutes < 0)
                    return (Outcome.InvalidData, schedule, deferred);
                jobs.Add(job);
            }

            // The shortest k jobs take no longer than any other subset of size k.
            jobs.Sort((a, b) => a.Minutes != b.Minutes
                ? a.Minutes.CompareTo(b.Minutes)
                : StringComparer.Ordinal.Compare(a.Id, b.Id));

            long cursor = now;
            foreach (var job in jobs)
            {
                // Check remaining time before adding, even for long.MaxValue.
                if (job.Minutes > departure - cursor)
                {
                    deferred.Add(job.Id);
                    continue;
                }

                long end = cursor + job.Minutes;
                schedule.Add((job.Id, cursor, end));
                cursor = end;
            }

            var status = jobs.Count > 0 && schedule.Count == 0 ? Outcome.Infeasible : Outcome.Success;
            return (status, schedule, deferred);
        }
    }
}
