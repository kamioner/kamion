using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeDelay
    {
        public readonly struct School
        {
            public readonly string Id;
            public readonly long DriveMinutes, EarliestMinute, ServiceMinutes, CloseMinute;

            // Drive time is measured from the preceding stop, or the depot for the first school.
            public School(string id, long driveMinutes, long earliestMinute, long serviceMinutes,
                long closeMinute = long.MaxValue)
            {
                Id = id;
                DriveMinutes = driveMinutes;
                EarliestMinute = earliestMinute;
                ServiceMinutes = serviceMinutes;
                CloseMinute = closeMinute;
            }
        }

        public readonly struct Start
        {
            public readonly string Id;
            public readonly long PlannedMinute, DelayedMinute;
            public long ShiftMinutes => DelayedMinute - PlannedMinute;

            internal Start(string id, long planned, long delayed)
            {
                Id = id;
                PlannedMinute = planned;
                DelayedMinute = delayed;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Success }

        public sealed class Result
        {
            public CargoFit.Verdict Verdict { get; }
            public Outcome Status { get; }
            public IReadOnlyList<Start> Starts { get; }
            // Null when every school is affected or the comparison is unavailable.
            public string FirstUnchangedId { get; }

            internal Result(CargoFit.Verdict verdict, Outcome status, Start[] starts = null,
                string firstUnchangedId = null)
            {
                Verdict = verdict;
                Status = status;
                Starts = starts == null ? null : Array.AsReadOnly(starts);
                FirstUnchangedId = firstUnchangedId;
            }
        }

        public static Result Compare(CargoFit.Feature? declared, long departureMinute,
            long delayMinutes, IReadOnlyList<School> route)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.CargoBlocked);

            if (departureMinute < 0 || delayMinutes < 0 || route == null || route.Count == 0)
                return new Result(verdict, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var starts = new Start[route.Count];
            string first = null;
            bool feasible = true;
            try
            {
                checked
                {
                    long planned = departureMinute;
                    long delayed = departureMinute + delayMinutes;
                    for (int i = 0; i < starts.Length; i++)
                    {
                        School school = route[i];
                        if (string.IsNullOrWhiteSpace(school.Id) || school.Id != school.Id.Trim() ||
                            !ids.Add(school.Id) || school.DriveMinutes < 0 || school.ServiceMinutes <= 0 ||
                            school.EarliestMinute < 0 || school.CloseMinute <= school.EarliestMinute)
                            return new Result(verdict, Outcome.InvalidData);

                        planned = Math.Max(planned + school.DriveMinutes, school.EarliestMinute);
                        delayed = Math.Max(delayed + school.DriveMinutes, school.EarliestMinute);
                        starts[i] = new Start(school.Id, planned, delayed);
                        if (first == null && planned == delayed) first = school.Id;

                        planned += school.ServiceMinutes;
                        delayed += school.ServiceMinutes;
                        // The delayed finish bounds both runs. Keep checking later input for errors.
                        if (delayed > school.CloseMinute) feasible = false;
                    }
                }
            }
            catch (OverflowException)
            {
                return new Result(verdict, Outcome.InvalidData);
            }

            return feasible
                ? new Result(verdict, Outcome.Success, starts, first)
                : new Result(verdict, Outcome.Infeasible);
        }
    }
}
