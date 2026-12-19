using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeRamp
    {
        // Outer dimensions including pallet, or inclusive gate limits.
        public readonly struct Envelope
        {
            public readonly string Id;
            public readonly long LengthMm, WidthMm, HeightMm;

            public Envelope(string id, long lengthMm, long widthMm, long heightMm)
            {
                Id = id;
                LengthMm = lengthMm;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        [Flags]
        public enum Orientation { None = 0, Straight = 1, QuarterTurn = 2 }

        public readonly struct Passage
        {
            public readonly string CrateId;
            // Null means the orientation clears the entire corridor.
            public readonly string StraightBlockedAt, QuarterTurnBlockedAt;
            public Orientation Allowed =>
                (StraightBlockedAt == null ? Orientation.Straight : Orientation.None) |
                (QuarterTurnBlockedAt == null ? Orientation.QuarterTurn : Orientation.None);

            internal Passage(string crateId, string straight, string turned)
            {
                CrateId = crateId;
                StraightBlockedAt = straight;
                QuarterTurnBlockedAt = turned;
            }
        }

        // Gates follow travel order. Independent crates are reported by ordinal ID.
        public static (CargoFit.Verdict Status, IReadOnlyList<Passage> Passages) Check(
            CargoFit.Feature? declared, IReadOnlyList<Envelope> crates, IReadOnlyList<Envelope> gates)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            Validate(crates, nameof(crates));
            Validate(gates, nameof(gates));
            var results = new Passage[crates.Count];
            for (int i = 0; i < crates.Count; i++)
            {
                var crate = crates[i];
                string straight = null, turned = null;
                foreach (var gate in gates)
                {
                    bool tooHigh = crate.HeightMm > gate.HeightMm;
                    if (straight == null && (tooHigh || crate.LengthMm > gate.LengthMm ||
                                             crate.WidthMm > gate.WidthMm))
                        straight = gate.Id;
                    if (turned == null && (tooHigh || crate.WidthMm > gate.LengthMm ||
                                           crate.LengthMm > gate.WidthMm))
                        turned = gate.Id;
                    if (straight != null && turned != null) break;
                }
                results[i] = new Passage(crate.Id, straight, turned);
            }
            Array.Sort(results, (x, y) => string.CompareOrdinal(x.CrateId, y.CrateId));
            return (status, Array.AsReadOnly(results));
        }

        private static void Validate(IReadOnlyList<Envelope> items, string name)
        {
            if (items == null) throw new ArgumentNullException(name);
            if (items.Count == 0) throw new ArgumentException("Empty list.", name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() || !ids.Add(item.Id))
                    throw new ArgumentException("Invalid or duplicate ID.", name);
                if (item.LengthMm <= 0 || item.WidthMm <= 0 || item.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(name, "Dimensions must be positive in mm.");
            }
        }
    }
}
