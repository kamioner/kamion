using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraParts
    {
        // Count denotes the required quantity on input and the missing quantity on output.
        public readonly struct Part
        {
            public readonly string SectionId, KindId;
            public readonly int Count;

            public Part(string sectionId, string kindId, int count)
            {
                SectionId = sectionId;
                KindId = kindId;
                Count = count;
            }
        }

        public readonly struct Instrument
        {
            public readonly string Id, SectionId, KindId;

            public Instrument(string id, string sectionId, string kindId)
            {
                Id = id;
                SectionId = sectionId;
                KindId = kindId;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Part> Missing { get; }
            public bool CanDepart => Missing.Count == 0;

            internal Plan(List<Part> missing) => Missing = missing.AsReadOnly();
        }

        // A blocked cargo returns no plan. Invalid scenario data raises ArgumentException.
        public static (CargoFit.Verdict Status, Plan Plan) Check(CargoFit.Feature? declared,
            IReadOnlyList<Part> required, IReadOnlyList<Instrument> working)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (required == null) throw new ArgumentNullException(nameof(required));
            if (working == null) throw new ArgumentNullException(nameof(working));
            if (required.Count == 0)
                throw new ArgumentException("At least one part is required.", nameof(required));

            var remaining = new Dictionary<(string Section, string Kind), int>();
            foreach (var part in required)
            {
                ValidateId(part.SectionId, nameof(required));
                ValidateId(part.KindId, nameof(required));
                if (part.Count <= 0)
                    throw new ArgumentOutOfRangeException(nameof(required), "Expected a positive quantity.");
                remaining.Add((part.SectionId, part.KindId), part.Count);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in working)
            {
                ValidateId(item.Id, nameof(working));
                ValidateId(item.SectionId, nameof(working));
                ValidateId(item.KindId, nameof(working));
                if (!ids.Add(item.Id))
                    throw new ArgumentException("Duplicate instrument ID.", nameof(working));

                // No aggregate sum: each balance stays between zero and its initial count.
                var key = (item.SectionId, item.KindId);
                if (remaining.TryGetValue(key, out int count) && count > 0)
                    remaining[key] = count - 1;
            }

            var missing = new List<Part>();
            foreach (var pair in remaining)
                if (pair.Value > 0)
                    missing.Add(new Part(pair.Key.Section, pair.Key.Kind, pair.Value));

            missing.Sort((a, b) =>
            {
                int section = string.CompareOrdinal(a.SectionId, b.SectionId);
                return section != 0 ? section : string.CompareOrdinal(a.KindId, b.KindId);
            });
            return (fit.Status, new Plan(missing));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Expected a non-empty ID.", parameter);
        }
    }
}
