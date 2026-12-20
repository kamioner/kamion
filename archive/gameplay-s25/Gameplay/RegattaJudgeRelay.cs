using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaJudgeRelay
    {
        public readonly struct Shift
        {
            public readonly string Id;
            public readonly long StartMinute, EndMinute, ReturnMinutes;

            public Shift(string id, long startMinute, long endMinute, long returnMinutes)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
                ReturnMinutes = returnMinutes;
            }
        }

        public enum Status { CargoBlocked, InvalidData, Infeasible, Success }

        // One radio per shift. A shortage still reports the required pool.
        public static (CargoFit.Verdict Fit, Status State, int? MinimumPool, long? FirstPeakMinute)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<Shift> shifts, int? available = null)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.CargoBlocked, null, null);
            if (shifts == null || available < 0)
                return (fit, Status.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var changes = new SortedDictionary<long, int>();
            foreach (var shift in shifts)
            {
                if (string.IsNullOrWhiteSpace(shift.Id) || !ids.Add(shift.Id) ||
                    shift.StartMinute < 0 || shift.EndMinute <= shift.StartMinute ||
                    shift.ReturnMinutes < 0 || shift.EndMinute > long.MaxValue - shift.ReturnMinutes)
                    return (fit, Status.InvalidData, null, null);

                long release = shift.EndMinute + shift.ReturnMinutes;
                changes.TryGetValue(shift.StartMinute, out int starts);
                changes[shift.StartMinute] = starts + 1;
                changes.TryGetValue(release, out int returns);
                changes[release] = returns - 1;
            }

            // Net changes implement [start, release) without transient peaks at handover.
            int busy = 0, peak = 0;
            long? firstPeak = null;
            foreach (var change in changes)
            {
                busy += change.Value;
                if (busy > peak)
                {
                    peak = busy;
                    firstPeak = change.Key;
                }
            }

            return (fit, peak > available ? Status.Infeasible : Status.Success, peak, firstPeak);
        }
    }
}
