using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackReplacement
    {
        public enum Status { InvalidInput, NoSolution, Complete }

        // Width and height stay oriented. Mass is grams; coating is an opaque ID.
        public readonly struct Spec
        {
            public readonly int WidthMm, HeightMm, ThicknessMm;
            public readonly string Coating;
            public readonly long MassG;

            public Spec(int widthMm, int heightMm, int thicknessMm, string coating, long massG)
            {
                WidthMm = widthMm;
                HeightMm = heightMm;
                ThicknessMm = thicknessMm;
                Coating = coating;
                MassG = massG;
            }

            internal (int, int, int, string) Key => (WidthMm, HeightMm, ThicknessMm, Coating);
        }

        // Minute is a simulation instant. Event order is Minute, then ordinal Id.
        public readonly struct Demand
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly Spec Pane;

            public Demand(string id, long minute, Spec pane)
            {
                Id = id;
                Minute = minute;
                Pane = pane;
            }
        }

        public readonly struct Spare
        {
            public readonly string Id;
            public readonly Spec Pane;

            public Spare(string id, Spec pane)
            {
                Id = id;
                Pane = pane;
            }
        }

        public readonly struct Assignment
        {
            public readonly string DemandId;
            public readonly string SpareId;
            public readonly long Minute;

            internal Assignment(string demandId, string spareId, long minute)
            {
                DemandId = demandId;
                SpareId = spareId;
                Minute = minute;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            public IReadOnlyList<Assignment> Assigned { get; }
            public IReadOnlyList<string> Shortages { get; }
            public IReadOnlyList<string> Unused { get; }
            public long AssignedMassG { get; }

            internal Result(Status state, List<Assignment> assigned, List<string> shortages,
                List<string> unused, long assignedMassG)
            {
                State = state;
                Assigned = assigned.AsReadOnly();
                Shortages = shortages.AsReadOnly();
                Unused = unused.AsReadOnly();
                AssignedMassG = assignedMassG;
            }
        }

        // WORKING_VALUE inputs are fictional. Each spare is consumed once.
        // NoSolution keeps the feasible assignments and lists remaining demand IDs.
        public static Result Evaluate(IReadOnlyList<Demand> damaged, IReadOnlyList<Spare> spares)
        {
            var empty = Empty(Status.InvalidInput);
            if (damaged == null || spares == null)
                return empty;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var demandCopy = new Demand[damaged.Count];
            for (int i = 0; i < damaged.Count; i++)
            {
                var demand = damaged[i];
                if (!ValidId(demand.Id) || !ids.Add(demand.Id) || demand.Minute < 0 ||
                    !ValidSpec(demand.Pane))
                    return empty;
                demandCopy[i] = demand;
            }

            var spareCopy = new Spare[spares.Count];
            for (int i = 0; i < spares.Count; i++)
            {
                var spare = spares[i];
                if (!ValidId(spare.Id) || !ids.Add(spare.Id) || !ValidSpec(spare.Pane))
                    return empty;
                spareCopy[i] = spare;
            }

            Array.Sort(demandCopy, (a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                return time != 0 ? time : string.CompareOrdinal(a.Id, b.Id);
            });

            var pools = new Dictionary<(int, int, int, string), SortedSet<string>>();
            var spareById = new Dictionary<string, Spare>(StringComparer.Ordinal);
            foreach (var spare in spareCopy)
            {
                spareById.Add(spare.Id, spare);
                var key = spare.Pane.Key;
                if (!pools.TryGetValue(key, out var pool))
                {
                    pool = new SortedSet<string>(StringComparer.Ordinal);
                    pools.Add(key, pool);
                }
                pool.Add(spare.Id);
            }

            var assigned = new List<Assignment>();
            var shortages = new List<string>();
            long mass = 0;
            try
            {
                foreach (var demand in demandCopy)
                {
                    if (!pools.TryGetValue(demand.Pane.Key, out var pool) || pool.Count == 0)
                    {
                        shortages.Add(demand.Id);
                        continue;
                    }

                    string spareId = pool.Min;
                    pool.Remove(spareId);
                    assigned.Add(new Assignment(demand.Id, spareId, demand.Minute));
                    mass = checked(mass + spareById[spareId].Pane.MassG);
                }
            }
            catch (OverflowException)
            {
                return empty;
            }

            var unused = new List<string>();
            foreach (var pool in pools.Values)
                unused.AddRange(pool);
            unused.Sort(StringComparer.Ordinal);

            var state = shortages.Count == 0 ? Status.Complete : Status.NoSolution;
            return new Result(state, assigned, shortages, unused, mass);
        }

        static Result Empty(Status status) =>
            new Result(status, new List<Assignment>(), new List<string>(),
                new List<string>(), 0);

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        static bool ValidSpec(Spec spec) =>
            spec.WidthMm > 0 && spec.HeightMm > 0 && spec.ThicknessMm > 0 &&
            spec.MassG > 0 && ValidId(spec.Coating);
    }
}
