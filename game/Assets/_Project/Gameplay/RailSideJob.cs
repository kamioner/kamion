using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailSideJob
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoSolution, Selected }

        public readonly struct Job
        {
            public readonly string Id;
            public readonly int ApproachMinutes, CourseMinutes, ReturnMinutes;

            public Job(string id, int approachMinutes, int courseMinutes, int returnMinutes)
            {
                Id = id;
                ApproachMinutes = approachMinutes;
                CourseMinutes = courseMinutes;
                ReturnMinutes = returnMinutes;
            }
        }

        // Simulation minutes from one epoch. Occupying [release, pickup) leaves zero spare minutes.
        public static (Outcome Status, string JobId, int? SpareMinutes) Choose(
            int release, int pickup, CargoFit.Feature? declared, IReadOnlyList<Job> jobs)
        {
            if (release < 0 || pickup <= release || jobs == null)
                return (Outcome.InvalidInput, null, null);

            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible,
                    null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            int bestSpare = -1;
            foreach (var job in jobs)
            {
                if (string.IsNullOrWhiteSpace(job.Id) || !ids.Add(job.Id) ||
                    job.ApproachMinutes < 0 || job.CourseMinutes <= 0 || job.ReturnMinutes < 0)
                    return (Outcome.InvalidInput, null, null);

                long spare = (long)pickup - release - job.ApproachMinutes - job.CourseMinutes - job.ReturnMinutes;
                if (spare < 0) continue;
                if (spare > bestSpare || (spare == bestSpare && string.CompareOrdinal(job.Id, bestId) < 0))
                {
                    bestId = job.Id;
                    bestSpare = (int)spare; // Bounded by the nonnegative int window length.
                }
            }

            if (bestId == null) return (Outcome.NoSolution, null, null);
            return (Outcome.Selected, bestId, bestSpare);
        }
    }
}
