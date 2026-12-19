using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageGateSlot
    {
        public readonly struct Closure
        {
            public readonly string Id;
            public readonly long FromMinute;
            public readonly long ToMinute;

            public Closure(string id, long fromMinute, long toMinute)
            {
                Id = id;
                FromMinute = fromMinute;
                ToMinute = toMinute;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Planned }

        public readonly struct Slot
        {
            public readonly long EntryMinute;
            public readonly long ExitMinute;
            public readonly long WaitMinutes;

            internal Slot(long entry, long exit, long wait)
            {
                EntryMinute = entry;
                ExitMinute = exit;
                WaitMinutes = wait;
            }
        }

        // Continuous simulation clock in whole minutes, without midnight rollover.
        public static (CargoFit.Verdict Fit, Outcome Status, Slot? Plan) Find(
            CargoFit.Feature? declared, long arrivalMinute, long maneuverMinutes,
            IReadOnlyList<Closure> closures)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (arrivalMinute < 0 || maneuverMinutes <= 0 || closures == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Closure>(closures.Count);
            foreach (var closure in closures)
            {
                if (string.IsNullOrWhiteSpace(closure.Id) || !ids.Add(closure.Id) ||
                    closure.FromMinute < 0 || closure.ToMinute <= closure.FromMinute)
                    return (fit, Outcome.InvalidData, null);
                ordered.Add(closure);
            }

            ordered.Sort((a, b) =>
            {
                int byStart = a.FromMinute.CompareTo(b.FromMinute);
                return byStart != 0 ? byStart : string.CompareOrdinal(a.Id, b.Id);
            });

            long entry = arrivalMinute;
            foreach (var closure in ordered)
            {
                // Skipping contained intervals and extending entry merges overlaps in one pass.
                if (closure.ToMinute <= entry) continue;
                if (closure.FromMinute - entry >= maneuverMinutes) break;
                entry = closure.ToMinute;
            }

            // After the final closure only the clock range can prevent completion.
            if (entry > long.MaxValue - maneuverMinutes)
                return (fit, Outcome.Infeasible, null);

            return (fit, Outcome.Planned, new Slot(entry, entry + maneuverMinutes, entry - arrivalMinute));
        }
    }
}
