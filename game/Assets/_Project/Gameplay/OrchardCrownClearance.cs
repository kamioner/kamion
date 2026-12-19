using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // Contract geometry in mm. Both kinds of spans are [StartMm, EndMm).
    public static class OrchardCrownClearance
    {
        public enum Outcome { InvalidData, MissingProfile, Fits, Blocked }

        public readonly struct Measurement
        {
            public readonly string PalletId;
            public readonly long? MarginMm;
            public readonly string LimitingSegmentId;

            internal Measurement(string palletId, long? margin, string segmentId)
            {
                PalletId = palletId;
                MarginMm = margin;
                LimitingSegmentId = segmentId;
            }
        }

        // A missing span prevents a minimum for that pallet. A known collision
        // still rules out the load even when another pallet lacks coverage.
        public static (CargoFit.Verdict Status, Outcome? Result, IReadOnlyList<Measurement> Pallets)
            Evaluate(CargoFit.Feature? declared,
                IReadOnlyList<(string Id, long StartMm, long EndMm, long HeightMm)> profile,
                IReadOnlyList<(string Id, long StartMm, long EndMm, long BaseMm, long CrownMm)> pallets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            var invalid = (fit.Status, (Outcome?)Outcome.InvalidData, (IReadOnlyList<Measurement>)null);
            if (profile == null || pallets == null || pallets.Count == 0)
                return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ceiling = new List<(string Id, long StartMm, long EndMm, long HeightMm)>(profile);
            ceiling.Sort((a, b) => a.StartMm.CompareTo(b.StartMm));
            long previousEnd = 0;
            foreach (var s in ceiling)
            {
                if (string.IsNullOrWhiteSpace(s.Id) || !ids.Add(s.Id) ||
                    s.StartMm < previousEnd || s.EndMm <= s.StartMm || s.HeightMm <= 0)
                    return invalid;
                previousEnd = s.EndMm;
            }

            ids.Clear();
            var readings = new List<Measurement>(pallets.Count);
            var result = Outcome.Fits;
            foreach (var p in pallets)
            {
                if (string.IsNullOrWhiteSpace(p.Id) || !ids.Add(p.Id) ||
                    p.StartMm < 0 || p.EndMm <= p.StartMm || p.BaseMm < 0 ||
                    p.CrownMm <= 0 || p.BaseMm > long.MaxValue - p.CrownMm)
                    return invalid;

                long top = p.BaseMm + p.CrownMm;
                long cursor = p.StartMm;
                long minimum = long.MaxValue;
                string limiting = null;
                foreach (var s in ceiling)
                {
                    if (s.EndMm <= cursor) continue;
                    if (s.StartMm > cursor) break;
                    if (s.HeightMm < minimum || (s.HeightMm == minimum &&
                        (limiting == null || string.CompareOrdinal(s.Id, limiting) < 0)))
                    {
                        minimum = s.HeightMm;
                        limiting = s.Id;
                    }
                    cursor = s.EndMm;
                    if (cursor >= p.EndMm) break;
                }

                if (cursor < p.EndMm)
                {
                    readings.Add(new Measurement(p.Id, null, null));
                    if (result == Outcome.Fits) result = Outcome.MissingProfile;
                    continue;
                }

                long margin = minimum - top;
                readings.Add(new Measurement(p.Id, margin, limiting));
                if (margin < 0) result = Outcome.Blocked;
            }
            return (fit.Status, result, readings.AsReadOnly());
        }
    }
}
