using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryCrew
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Scheduled }

        public readonly struct Shift
        {
            public readonly string CrewId;
            public readonly long Start;
            public readonly long End;

            public Shift(string crewId, long start, long end)
            {
                CrewId = crewId;
                Start = start;
                End = end;
            }
        }

        // Nonnegative simulation minutes from one epoch, [start, end).
        // Slot covers exactly the requested unloading time.
        public static (Outcome Status, Shift? Slot) Find(
            CargoFit.Feature? declared, long driverStart, long driverEnd,
            long unloadMinutes, IReadOnlyList<Shift> shifts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);

            if (driverStart < 0 || driverEnd <= driverStart || unloadMinutes <= 0 || shifts == null)
                return (Outcome.InvalidInput, null);

            var ordered = new List<Shift>(shifts.Count);
            foreach (var shift in shifts)
            {
                if (string.IsNullOrWhiteSpace(shift.CrewId) || shift.Start < 0 || shift.End <= shift.Start)
                    return (Outcome.InvalidInput, null);
                ordered.Add(shift);
            }

            ordered.Sort((a, b) =>
            {
                int byId = string.CompareOrdinal(a.CrewId, b.CrewId);
                return byId != 0 ? byId : a.Start.CompareTo(b.Start);
            });

            Shift? best = null;
            Shift block = default;
            foreach (var shift in ordered)
            {
                if (shift.CrewId != block.CrewId || shift.Start > block.End)
                    block = shift;
                else
                    block = new Shift(block.CrewId, block.Start, Math.Max(block.End, shift.End));

                long start = Math.Max(driverStart, block.Start);
                long end = Math.Min(driverEnd, block.End);
                // Ordinal traversal resolves ties. Check capacity before adding to start.
                if (end - start >= unloadMinutes && (!best.HasValue || start < best.Value.Start))
                    best = new Shift(block.CrewId, start, checked(start + unloadMinutes));
            }

            return (best.HasValue ? Outcome.Scheduled : Outcome.NoSolution, best);
        }
    }
}
