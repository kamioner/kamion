using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressFormRelay
    {
        public enum Outcome { CargoRejected, InvalidData, Feasible, Infeasible }

        public readonly struct Workshop
        {
            public readonly string Id;
            public readonly long Opens, Closes, Duration, Setup, Teardown;

            public Workshop(string id, long opens, long closes, long duration, long setup, long teardown)
            {
                Id = id;
                Opens = opens;
                Closes = closes;
                Duration = duration;
                Setup = setup;
                Teardown = teardown;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Cargo { get; }
            public Outcome Status { get; }
            public IReadOnlyList<long> Starts { get; }
            public string FirstMissedId { get; }
            public long LateMinutes { get; }

            internal Result(CargoFit.Verdict cargo, Outcome status, long[] starts = null,
                string firstMissedId = null, long lateMinutes = 0)
            {
                Cargo = cargo;
                Status = status;
                Starts = Array.AsReadOnly(starts ?? Array.Empty<long>());
                FirstMissedId = firstMissedId;
                LateMinutes = lateMinutes;
            }
        }

        // All times are simulation minutes. The form is mounted at the first workshop
        // at readyAt. Travel[i] connects workshops i and i+1 in the supplied order.
        public static Result Plan(CargoFit.Feature? declared, long readyAt,
            IReadOnlyList<Workshop> workshops, IReadOnlyList<long> travel)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return new Result(cargo, Outcome.CargoRejected);

            if (readyAt < 0 || workshops == null || workshops.Count == 0 ||
                travel == null || travel.Count != workshops.Count - 1)
                return new Result(cargo, Outcome.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var starts = new long[workshops.Count];
            string missed = null;
            long late = 0;
            try
            {
                checked
                {
                    for (int i = 0; i < workshops.Count; i++)
                    {
                        var show = workshops[i];
                        if (string.IsNullOrWhiteSpace(show.Id) || !ids.Add(show.Id) ||
                            show.Opens < 0 || show.Closes <= show.Opens || show.Duration <= 0 ||
                            show.Setup < 0 || show.Teardown < 0)
                            return new Result(cargo, Outcome.InvalidData);

                        if (i > 0)
                        {
                            long drive = travel[i - 1];
                            if (drive < 0) return new Result(cargo, Outcome.InvalidData);
                            readyAt += workshops[i - 1].Teardown + drive + show.Setup;
                        }

                        starts[i] = Math.Max(readyAt, show.Opens);
                        readyAt = starts[i] + show.Duration;
                        if (missed == null && readyAt > show.Closes)
                        {
                            missed = show.Id;
                            late = readyAt - show.Closes;
                        }
                    }
                }
            }
            catch (OverflowException)
            {
                return new Result(cargo, Outcome.InvalidData);
            }

            return new Result(cargo, missed == null ? Outcome.Feasible : Outcome.Infeasible,
                starts, missed, late);
        }
    }
}
