using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ChessCrates
    {
        public readonly struct Set
        {
            public readonly string Id;
            public readonly string SectionId;
            public readonly long MassG;

            public Set(string id, string sectionId, long massG)
            {
                Id = id;
                SectionId = sectionId;
                MassG = massG;
            }
        }

        public sealed class Crate
        {
            public string SectionId { get; }
            public IReadOnlyList<string> SetIds { get; }
            public long GrossG { get; }
            public int FreeSlots { get; }

            internal Crate(string sectionId, List<string> ids, long grossG, int slots)
            {
                SectionId = sectionId;
                SetIds = ids.AsReadOnly();
                GrossG = grossG;
                FreeSlots = slots - ids.Count;
            }
        }

        public enum Outcome { Packed, InvalidData, Infeasible }

        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Crate> Manifest) Pack(
            CargoFit.Feature? declared, IReadOnlyList<Set> sets, long tareG, long maxGrossG, int slots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (sets == null || tareG < 0 || maxGrossG <= 0 || slots <= 0)
                return (fit, Outcome.InvalidData, null);

            // Validate the entire input before reporting a capacity failure.
            var seen = new HashSet<string>(StringComparer.Ordinal);
            long capacityG = maxGrossG - tareG;
            bool tooHeavy = false;
            foreach (var set in sets)
            {
                if (string.IsNullOrWhiteSpace(set.Id) || string.IsNullOrWhiteSpace(set.SectionId)
                    || set.MassG <= 0 || !seen.Add(set.Id))
                    return (fit, Outcome.InvalidData, null);
                tooHeavy |= set.MassG > capacityG;
            }
            if (tooHeavy)
                return (fit, Outcome.Infeasible, null);

            var manifest = new List<Crate>();
            int next = 0;
            while (next < sets.Count)
            {
                string section = sets[next].SectionId;
                var ids = new List<string>();
                long grossG = tareG;
                while (next < sets.Count && ids.Count < slots)
                {
                    var set = sets[next];
                    if (set.SectionId != section || set.MassG > maxGrossG - grossG)
                        break;
                    ids.Add(set.Id);
                    grossG = checked(grossG + set.MassG);
                    next++;
                }
                manifest.Add(new Crate(section, ids, grossG, slots));
            }
            return (fit, Outcome.Packed, manifest.AsReadOnly());
        }
    }
}
