using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class PipeCradleSlots
    {
        public readonly struct Pipe
        {
            public readonly string Id;
            public readonly int DiameterMm;

            public Pipe(string id, int diameterMm)
            {
                Id = id;
                DiameterMm = diameterMm;
            }
        }

        public readonly struct Slot
        {
            public readonly string Id;
            public readonly int DiameterMm;
            public readonly bool Damaged;

            public Slot(string id, int diameterMm, bool damaged = false)
            {
                Id = id;
                DiameterMm = diameterMm;
                Damaged = damaged;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyDictionary<string, string> SlotByPipe { get; }
            public IReadOnlyList<string> Unassigned { get; }
            public bool Complete => Unassigned.Count == 0;

            internal Plan(Dictionary<string, string> assignments, List<string> unassigned)
            {
                SlotByPipe = new ReadOnlyDictionary<string, string>(assignments);
                Unassigned = unassigned.AsReadOnly();
            }
        }

        // Invalid definitions throw. Insufficient capacity returns a partial plan.
        public static (CargoFit.Verdict Verdict, Plan Result) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Pipe> pipes, IReadOnlyList<Slot> slots)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            if (pipes == null) throw new ArgumentNullException(nameof(pipes));
            if (slots == null) throw new ArgumentNullException(nameof(slots));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Pipe>();
            foreach (var pipe in pipes)
            {
                Validate(pipe.Id, pipe.DiameterMm, ids, nameof(pipes));
                ordered.Add(pipe);
            }

            ids.Clear();
            var usable = new List<Slot>();
            foreach (var slot in slots)
            {
                Validate(slot.Id, slot.DiameterMm, ids, nameof(slots));
                if (!slot.Damaged) usable.Add(slot);
            }

            ordered.Sort((a, b) => a.DiameterMm != b.DiameterMm
                ? b.DiameterMm.CompareTo(a.DiameterMm) : string.CompareOrdinal(a.Id, b.Id));
            usable.Sort((a, b) => a.DiameterMm != b.DiameterMm
                ? b.DiameterMm.CompareTo(a.DiameterMm) : string.CompareOrdinal(b.Id, a.Id));

            // Smaller pipes keep all previous candidates. Push ties in reverse ID
            // order so the top always holds the smallest fit with the lowest ID.
            var free = new Stack<string>();
            var assignments = new Dictionary<string, string>(StringComparer.Ordinal);
            var unassigned = new List<string>();
            int next = 0;
            foreach (var pipe in ordered)
            {
                while (next < usable.Count && usable[next].DiameterMm >= pipe.DiameterMm)
                    free.Push(usable[next++].Id);

                if (free.Count == 0) unassigned.Add(pipe.Id);
                else assignments.Add(pipe.Id, free.Pop());
            }

            return (verdict, new Plan(assignments, unassigned));
        }

        private static void Validate(string id, int diameterMm, HashSet<string> ids, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim() || !ids.Add(id))
                throw new ArgumentException("Expected a unique, nonblank, trimmed ID.", parameter);
            if (diameterMm <= 0)
                throw new ArgumentOutOfRangeException(parameter, "Diameter must be positive in mm.");
        }
    }
}
