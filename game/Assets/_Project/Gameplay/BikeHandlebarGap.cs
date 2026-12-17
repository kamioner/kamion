using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BikeHandlebarGap
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoOverlap, Overlap }

        public readonly struct Bike
        {
            public readonly string Id;
            public readonly int Level, PositionMm, LeftMm, RightMm;

            public Bike(string id, int level, int positionMm, int leftMm, int rightMm)
            {
                Id = id;
                Level = level;
                PositionMm = positionMm;
                LeftMm = leftMm;
                RightMm = rightMm;
            }

            // Widen before arithmetic so both endpoints and their difference fit.
            internal long Start => (long)PositionMm - LeftMm;
            internal long End => (long)PositionMm + RightMm;
        }

        public readonly struct Collision
        {
            public readonly int Level;
            public readonly string FirstId, SecondId;
            public readonly long OverlapMm;

            internal Collision(Bike first, Bike second, long overlapMm)
            {
                Level = first.Level;
                FirstId = first.Id;
                SecondId = second.Id;
                OverlapMm = overlapMm;
            }
        }

        // One first collision per level, returned in order of detection.
        public static (Outcome Status, IReadOnlyList<Collision> Collisions) Check(
            CargoFit.Feature? declared, IReadOnlyList<Bike> bikes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, Array.Empty<Collision>());
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, Array.Empty<Collision>());
            if (bikes == null)
                return (Outcome.InvalidInput, Array.Empty<Collision>());

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var sorted = new List<Bike>(bikes.Count);
            foreach (var bike in bikes)
            {
                if (string.IsNullOrWhiteSpace(bike.Id) || !ids.Add(bike.Id) ||
                    bike.LeftMm < 0 || bike.RightMm < 0)
                    return (Outcome.InvalidInput, Array.Empty<Collision>());
                if (bike.Start < bike.End) sorted.Add(bike);
            }

            sorted.Sort((a, b) =>
            {
                int order = a.PositionMm.CompareTo(b.PositionMm);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            var collisions = new List<Collision>();
            var previous = new Dictionary<int, List<Bike>>();
            var resolved = new HashSet<int>();
            foreach (var bike in sorted)
            {
                if (resolved.Contains(bike.Level)) continue;
                if (!previous.TryGetValue(bike.Level, out var level))
                    previous.Add(bike.Level, level = new List<Bike>());

                // Until the first hit, nonempty intervals are disjoint and ordered
                // by start, so their ends are increasing. Find the first end > start.
                int low = 0, high = level.Count;
                while (low < high)
                {
                    int mid = low + (high - low) / 2;
                    if (level[mid].End <= bike.Start) low = mid + 1;
                    else high = mid;
                }

                if (low < level.Count && level[low].Start < bike.End)
                {
                    var first = level[low];
                    // At most two disjoint nonempty bars can share a mount.
                    if (low + 1 < level.Count)
                    {
                        var next = level[low + 1];
                        if (next.PositionMm == first.PositionMm && next.Start < bike.End &&
                            string.CompareOrdinal(next.Id, first.Id) < 0)
                            first = next;
                    }
                    long length = Math.Min(first.End, bike.End) - Math.Max(first.Start, bike.Start);
                    collisions.Add(new Collision(first, bike, length));
                    resolved.Add(bike.Level);
                }
                // At a shared mount the left-only bar may follow the right-only bar by ID.
                else level.Insert(low, bike);
            }

            return (collisions.Count == 0 ? Outcome.NoOverlap : Outcome.Overlap, collisions);
        }
    }
}
