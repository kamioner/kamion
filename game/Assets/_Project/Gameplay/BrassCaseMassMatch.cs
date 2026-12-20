using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class BrassCaseMassMatch
    {
        public sealed class Section
        {
            public string Id, InstrumentType;
            public int MinGrams, MaxGrams, Required;
        }

        public sealed class Case
        {
            public string Id, SectionId, InstrumentType;
            public int Grams;
            public bool Damaged;
        }

        public enum Outcome { InvalidData, Infeasible, Covered }

        public sealed class Allocation
        {
            public string SectionId { get; }
            public int Missing { get; internal set; }
            public List<string> Selected { get; } = new List<string>();
            public List<string> Surplus { get; } = new List<string>();
            public List<string> Damaged { get; } = new List<string>();
            public List<string> WrongType { get; } = new List<string>();
            public List<string> OutsideRange { get; } = new List<string>();

            internal Allocation(Section section)
            {
                SectionId = section.Id;
                Missing = section.Required;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<Allocation> Sections)
            Match(CargoFit.Feature? declared, IReadOnlyList<Section> sections, IReadOnlyList<Case> cases)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (sections == null || cases == null)
                return (fit, Outcome.InvalidData, null);

            var groups = new SortedDictionary<string, (Section Rule, Allocation Result)>(StringComparer.Ordinal);
            foreach (var section in sections)
            {
                if (section == null || string.IsNullOrWhiteSpace(section.Id) ||
                    string.IsNullOrWhiteSpace(section.InstrumentType) || groups.ContainsKey(section.Id) ||
                    section.MinGrams < 0 || section.MaxGrams < section.MinGrams || section.Required < 0)
                    return (fit, Outcome.InvalidData, null);

                groups.Add(section.Id, (section, new Allocation(section)));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in cases.OrderBy(c => c?.Id, StringComparer.Ordinal))
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    string.IsNullOrWhiteSpace(item.InstrumentType) || item.Grams <= 0 ||
                    string.IsNullOrWhiteSpace(item.SectionId) || !groups.TryGetValue(item.SectionId, out var group))
                    return (fit, Outcome.InvalidData, null);

                var rule = group.Rule;
                var result = group.Result;
                // One rejection per case, in priority order.
                if (item.Damaged)
                    result.Damaged.Add(item.Id);
                else if (item.InstrumentType != rule.InstrumentType)
                    result.WrongType.Add(item.Id);
                else if (item.Grams < rule.MinGrams || item.Grams > rule.MaxGrams)
                    result.OutsideRange.Add(item.Id);
                else if (result.Missing == 0)
                    result.Surplus.Add(item.Id);
                else
                {
                    result.Selected.Add(item.Id);
                    result.Missing--;
                }
            }

            var allocations = groups.Values.Select(group => group.Result).ToArray();
            var status = allocations.Any(a => a.Missing > 0) ? Outcome.Infeasible : Outcome.Covered;
            return (fit, status, allocations);
        }
    }
}
