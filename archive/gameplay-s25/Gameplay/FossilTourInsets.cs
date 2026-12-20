using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FossilTourInsets
    {
        public readonly struct Specimen
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm, ClearanceMm;
            public readonly bool AllowQuarterTurn;

            public Specimen(string id, int widthMm, int heightMm, int clearanceMm, bool allowQuarterTurn)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                ClearanceMm = clearanceMm;
                AllowQuarterTurn = allowQuarterTurn;
            }
        }

        public readonly struct Recess
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm;

            public Recess(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }

            internal long Area => (long)WidthMm * HeightMm;
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string SpecimenId, string RecessId, bool QuarterTurn)> Placements { get; }
            public IReadOnlyList<string> Missing { get; }

            internal Plan(List<(string, string, bool)> placements, List<string> missing)
            {
                Placements = placements.AsReadOnly();
                Missing = missing.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Plan Result) Assign(CargoFit.Feature? declared,
            IReadOnlyList<Specimen> specimens, IReadOnlyList<Recess> recesses)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (specimens == null) throw new ArgumentNullException(nameof(specimens));
            if (recesses == null) throw new ArgumentNullException(nameof(recesses));

            var free = new List<Recess>(recesses);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in free)
                Validate(ids, r.Id, r.WidthMm, r.HeightMm, nameof(recesses));

            // For a fixed specimen, subtracting its padded area cannot change this order.
            free.Sort((a, b) => a.Area != b.Area
                ? a.Area.CompareTo(b.Area) : string.CompareOrdinal(a.Id, b.Id));

            ids.Clear();
            var placements = new List<(string, string, bool)>();
            var missing = new List<string>();
            foreach (var s in specimens)
            {
                Validate(ids, s.Id, s.WidthMm, s.HeightMm, nameof(specimens));
                if (s.ClearanceMm < 0) throw new ArgumentOutOfRangeException(nameof(specimens));
                int width = checked(s.WidthMm + 2 * s.ClearanceMm);
                int height = checked(s.HeightMm + 2 * s.ClearanceMm);

                int index = free.FindIndex(r => (width <= r.WidthMm && height <= r.HeightMm) ||
                    (s.AllowQuarterTurn && height <= r.WidthMm && width <= r.HeightMm));
                if (index < 0)
                {
                    missing.Add(s.Id);
                    continue;
                }

                var chosen = free[index];
                placements.Add((s.Id, chosen.Id, width > chosen.WidthMm || height > chosen.HeightMm));
                free.RemoveAt(index);
            }
            return (status, new Plan(placements, missing));
        }

        private static void Validate(HashSet<string> ids, string id, int width, int height, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                throw new ArgumentException("Expected a nonblank, unique ID.", parameter);
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(parameter);
        }
    }
}
