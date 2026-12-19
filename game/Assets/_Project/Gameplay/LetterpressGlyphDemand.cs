using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressGlyphDemand
    {
        public readonly struct Demand
        {
            public readonly string TypefaceId;
            public readonly char Glyph;
            public readonly long Required;
            public readonly int Available;
            public long Missing => Math.Max(0L, Required - Available);

            internal Demand(string typefaceId, char glyph, long required, int available)
            {
                TypefaceId = typefaceId;
                Glyph = glyph;
                Required = required;
                Available = available;
            }
        }

        // Null plan means CargoFit blocked evaluation. A positive Missing prevents composition.
        // Each (typeface, glyph) has at most one stock entry. Omitted entries mean zero.
        public static (CargoFit.Verdict Status, IReadOnlyList<Demand> Plan) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<string> typefaceIds,
            IReadOnlyList<(string TypefaceId, char Glyph, int Count)> stock,
            IReadOnlyList<(string TypefaceId, string Text)> lines, int copies)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            // The same composition is reused for every impression.
            if (copies <= 0) throw new ArgumentOutOfRangeException(nameof(copies));
            if (typefaceIds == null) throw new ArgumentNullException(nameof(typefaceIds));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (lines == null) throw new ArgumentNullException(nameof(lines));

            var faces = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in typefaceIds)
                if (string.IsNullOrWhiteSpace(id) || !id.IsNormalized() || !faces.Add(id))
                    throw new ArgumentException("Expected unique NFC typeface IDs.", nameof(typefaceIds));

            var available = new Dictionary<(string, char), int>();
            foreach (var item in stock)
            {
                var key = (item.TypefaceId, item.Glyph);
                if (!faces.Contains(item.TypefaceId) || item.Count < 0 ||
                    char.IsSurrogate(item.Glyph) || !item.Glyph.ToString().IsNormalized() ||
                    available.ContainsKey(key))
                    throw new ArgumentException("Invalid or duplicate glyph stock.", nameof(stock));
                available.Add(key, item.Count);
            }

            var required = new Dictionary<(string Face, char Glyph), long>();
            foreach (var line in lines)
            {
                if (!faces.Contains(line.TypefaceId) || line.Text == null || !line.Text.IsNormalized())
                    throw new ArgumentException("Expected a known typeface and NFC text.", nameof(lines));
                foreach (char glyph in line.Text)
                {
                    if (glyph == ' ') continue;
                    if (char.IsSurrogate(glyph))
                        throw new ArgumentException("Only BMP characters are supported.", nameof(lines));
                    var key = (line.TypefaceId, glyph);
                    required.TryGetValue(key, out long count);
                    required[key] = checked(count + 1);
                }
            }

            var plan = new List<Demand>(required.Count);
            foreach (var entry in required)
            {
                available.TryGetValue(entry.Key, out int count);
                plan.Add(new Demand(entry.Key.Face, entry.Key.Glyph, entry.Value, count));
            }
            plan.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.TypefaceId, b.TypefaceId);
                return order != 0 ? order : a.Glyph.CompareTo(b.Glyph);
            });
            return (fit.Status, plan.AsReadOnly());
        }
    }
}
