using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryGatePass
    {
        public enum Outcome { NotEvaluated, InvalidData, Infeasible, Scheduled }

        // Absolute simulation minutes [Start, End), in chronological order per gate.
        public readonly struct Closure
        {
            public readonly string Id;
            public readonly long Start, End;

            public Closure(string id, long start, long end)
            {
                Id = id;
                Start = start;
                End = end;
            }
        }

        public readonly struct Gate
        {
            public readonly string Id;
            public readonly long TravelMinutes, CrossingMinutes, ClearanceMm, LimitGrams;
            public readonly IReadOnlyList<Closure> Closures;

            public Gate(string id, long travelMinutes, long crossingMinutes, long clearanceMm,
                long limitGrams, IReadOnlyList<Closure> closures)
            {
                Id = id;
                TravelMinutes = travelMinutes;
                CrossingMinutes = crossingMinutes;
                ClearanceMm = clearanceMm;
                LimitGrams = limitGrams;
                Closures = closures;
            }
        }

        public readonly struct Passage
        {
            public readonly string GateId;
            public readonly long FinishMinute, WaitMinutes;

            internal Passage(string gateId, long finishMinute, long waitMinutes)
            {
                GateId = gateId;
                FinishMinute = finishMinute;
                WaitMinutes = waitMinutes;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, Passage? Result) Plan(
            CargoFit.Feature? declared, long departureMinute, long heightMm, long massGrams,
            Gate front, Gate rear)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null);

            Passage? best = null;
            if (departureMinute < 0 || heightMm <= 0 || massGrams <= 0 || front.Id == rear.Id ||
                !TryConsider(front) || !TryConsider(rear))
                return (fit, Outcome.InvalidData, null);

            return (fit, best.HasValue ? Outcome.Scheduled : Outcome.Infeasible, best);

            bool TryConsider(Gate gate)
            {
                if (!ValidId(gate.Id) || gate.TravelMinutes < 0 || gate.CrossingMinutes <= 0 ||
                    gate.ClearanceMm <= 0 || gate.LimitGrams <= 0 || gate.Closures == null ||
                    gate.TravelMinutes > long.MaxValue - departureMinute)
                    return false;

                long arrival = departureMinute + gate.TravelMinutes;
                long start = arrival;
                long previous = -1;
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var block in gate.Closures)
                {
                    if (!ValidId(block.Id) || !ids.Add(block.Id) || block.Start < 0 ||
                        block.Start < previous || block.End <= block.Start)
                        return false;
                    previous = block.Start;

                    // A partial crossing cannot be resumed after a closure.
                    if (block.End > start && block.Start - start < gate.CrossingMinutes)
                        start = block.End;
                }

                if (gate.CrossingMinutes > long.MaxValue - start)
                    return false;
                if (heightMm > gate.ClearanceMm || massGrams > gate.LimitGrams)
                    return true;

                long finish = start + gate.CrossingMinutes;
                if (!best.HasValue || finish < best.Value.FinishMinute ||
                    (finish == best.Value.FinishMinute && string.CompareOrdinal(gate.Id, best.Value.GateId) < 0))
                    best = new Passage(gate.Id, finish, start - arrival);
                return true;
            }
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
