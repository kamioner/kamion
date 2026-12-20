using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourPanels
    {
        public readonly struct Section
        {
            public readonly string Id;
            public readonly long LengthMm;

            public Section(string id, long lengthMm)
            {
                Id = id;
                LengthMm = lengthMm;
            }
        }

        public sealed class Plan
        {
            public long Total { get; }
            public IReadOnlyList<(string Id, long Count)> BySection { get; }

            internal Plan(long total, (string Id, long Count)[] counts)
            {
                Total = total;
                BySection = Array.AsReadOnly(counts);
            }
        }

        // Invalid definitions throw ArgumentException. A blocked trip has no plan.
        // Sections are independent definitions, returned in ordinal ID order.
        public static (CargoFit.Verdict Status, Plan Result) Calculate(
            CargoFit.Feature? declared, long panelMm, long overlapMm, IReadOnlyList<Section> sections)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (panelMm <= 0)
                throw new ArgumentOutOfRangeException(nameof(panelMm));
            if (overlapMm < 0 || overlapMm >= panelMm)
                throw new ArgumentOutOfRangeException(nameof(overlapMm));
            if (sections == null)
                throw new ArgumentNullException(nameof(sections));
            if (sections.Count == 0)
                throw new ArgumentException("At least one section is required.", nameof(sections));

            long advance = panelMm - overlapMm;
            long total = 0;
            var counts = new (string Id, long Count)[sections.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < counts.Length; i++)
            {
                Section section = sections[i];
                if (string.IsNullOrWhiteSpace(section.Id) || section.Id.Trim() != section.Id ||
                    !ids.Add(section.Id))
                    throw new ArgumentException("Invalid or duplicate section ID.", nameof(sections));
                if (section.LengthMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(sections));

                // First panel covers its full length. Round only the remainder up,
                // using (remaining - 1) to avoid overflowing near long.MaxValue.
                long remaining = section.LengthMm - panelMm;
                long count = remaining <= 0 ? 1 : 2 + (remaining - 1) / advance;
                total = checked(total + count);
                counts[i] = (section.Id, count);
            }

            Array.Sort(counts, (a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            return (fit.Status, new Plan(total, counts));
        }
    }
}
