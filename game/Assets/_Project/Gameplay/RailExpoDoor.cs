using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailExpoDoor
    {
        public enum Outcome { Invalid, Blocked, Passed }

        // The upright crate presents either base edge across the opening.
        public readonly struct Orientation
        {
            public readonly string Id;
            public readonly bool Turned;

            public Orientation(string id, bool turned)
            {
                Id = id;
                Turned = turned;
            }
        }

        public readonly struct Opening
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm;
            public readonly IReadOnlyList<string> AllowedIds;

            public Opening(string id, int widthMm, int heightMm, IReadOnlyList<string> allowedIds)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                AllowedIds = allowedIds;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string BlockedAt, OrientationId;
            // Smallest remaining span across either axis after both clearances.
            public readonly int? ReserveMm;

            internal Result(Outcome status, string blockedAt = null, string orientationId = null,
                int? reserveMm = null)
            {
                Status = status;
                BlockedAt = blockedAt;
                OrientationId = orientationId;
                ReserveMm = reserveMm;
            }
        }

        public static (CargoFit.Verdict Verdict, Result? Passage) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm, int heightMm, int clearanceMm,
            IReadOnlyList<Orientation> options, IReadOnlyList<Opening> route)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            var invalid = new Result(Outcome.Invalid);
            if (widthMm <= 0 || depthMm <= 0 || heightMm <= 0 || clearanceMm < 0 ||
                options == null || options.Count == 0 || route == null || route.Count == 0)
                return (verdict, invalid);

            var widths = new Dictionary<string, int>(StringComparer.Ordinal);
            var positions = new HashSet<bool>();
            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var option in options)
            {
                if (string.IsNullOrWhiteSpace(option.Id) || widths.ContainsKey(option.Id) ||
                    !positions.Add(option.Turned))
                    return (verdict, invalid);
                widths.Add(option.Id, option.Turned ? depthMm : widthMm);
                remaining.Add(option.Id, int.MaxValue);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var allowed = new HashSet<string>(StringComparer.Ordinal);
            long padding = 2L * clearanceMm;
            string blockedAt = null;
            foreach (var door in route)
            {
                if (string.IsNullOrWhiteSpace(door.Id) || !seen.Add(door.Id) ||
                    door.WidthMm <= 0 || door.HeightMm <= 0 || door.AllowedIds == null)
                    return (verdict, invalid);

                allowed.Clear();
                foreach (string id in door.AllowedIds)
                    if (id == null || !widths.ContainsKey(id) || !allowed.Add(id))
                        return (verdict, invalid);

                // Validate the entire route even after the last option is lost.
                if (blockedAt != null)
                    continue;

                foreach (var option in options)
                {
                    string id = option.Id;
                    if (!remaining.TryGetValue(id, out int previous))
                        continue;
                    long spare = Math.Min(door.WidthMm - padding - widths[id],
                        door.HeightMm - padding - heightMm);
                    if (!allowed.Contains(id) || spare < 0)
                        remaining.Remove(id);
                    else
                        remaining[id] = checked((int)Math.Min(previous, spare));
                }
                if (remaining.Count == 0)
                    blockedAt = door.Id;
            }

            if (blockedAt != null)
                return (verdict, new Result(Outcome.Blocked, blockedAt));

            string best = null;
            int reserve = -1;
            foreach (var pair in remaining)
            {
                if (pair.Value > reserve ||
                    (pair.Value == reserve && string.CompareOrdinal(pair.Key, best) < 0))
                {
                    best = pair.Key;
                    reserve = pair.Value;
                }
            }
            return (verdict, new Result(Outcome.Passed, orientationId: best, reserveMm: reserve));
        }
    }
}
