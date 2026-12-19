using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardTieBands
    {
        public readonly struct Zone
        {
            public readonly string Id;
            public readonly int StartMm;
            public readonly int EndMm;

            public Zone(string id, int startMm, int endMm)
            {
                Id = id;
                StartMm = startMm;
                EndMm = endMm;
            }
        }

        public enum Outcome { InvalidData, NoSpace, Placed }

        // All heights are nonnegative. Only the intersection of each [start, end)
        // with the rack matters. A missing outcome means CargoFit blocked the operation.
        public static (CargoFit.Verdict Verdict, Outcome? Status, int? LowerMm) FindLowest(
            CargoFit.Feature? declared, int bottomMm, int topMm, int widthMm,
            IReadOnlyList<Zone> forbidden)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (bottomMm < 0 || topMm <= bottomMm || widthMm <= 0 || forbidden == null)
                return (verdict, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var zones = new List<Zone>();
            foreach (var zone in forbidden)
            {
                if (string.IsNullOrWhiteSpace(zone.Id) || !ids.Add(zone.Id) ||
                    zone.StartMm < 0 || zone.EndMm <= zone.StartMm)
                    return (verdict, Outcome.InvalidData, null);

                if (zone.StartMm < topMm && zone.EndMm > bottomMm)
                    zones.Add(zone);
            }

            zones.Sort((a, b) =>
            {
                int order = a.StartMm.CompareTo(b.StartMm);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Compare distances to avoid overflowing candidate + width.
            int candidate = bottomMm;
            foreach (var zone in zones)
            {
                if (zone.StartMm - candidate >= widthMm)
                    return (verdict, Outcome.Placed, candidate);
                candidate = Math.Max(candidate, zone.EndMm);
            }

            if (topMm - candidate >= widthMm)
                return (verdict, Outcome.Placed, candidate);
            return (verdict, Outcome.NoSpace, null);
        }
    }
}
