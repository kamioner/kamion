using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkLockers
    {
        public enum Status { Unknown, Incompatible, InvalidData, Blocked, Ready }
        public enum Facing { WidthAcross, DepthAcross }
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly int WidthMm, DepthMm, HeightMm;

            public Crate(string id, int widthMm, int depthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                DepthMm = depthMm;
                HeightMm = heightMm;
            }
        }

        public readonly struct Opening
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm;
            public readonly bool TurnBefore;

            public Opening(string id, int widthMm, int heightMm, bool turnBefore = false)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                TurnBefore = turnBefore;
            }
        }

        public sealed class Passage
        {
            public string CrateId { get; }
            // One facing per opening in route order, up to the first blockage.
            public IReadOnlyList<Facing> Facings { get; }
            public string BlockedAt { get; }

            internal Passage(string id, List<Facing> facings, string blockedAt)
            {
                CrateId = id;
                Facings = facings.AsReadOnly();
                BlockedAt = blockedAt;
            }
        }

        public static (Status State, IReadOnlyList<Passage> Plan, Passage FirstBlock) Check(
            CargoFit.Feature? declared, IReadOnlyList<Crate> crates, IReadOnlyList<Opening> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null, null);
            if (crates == null || crates.Count == 0 || route == null || route.Count == 0)
                return (Status.InvalidData, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var door in route)
                if (string.IsNullOrWhiteSpace(door.Id) || !ids.Add(door.Id) ||
                    door.WidthMm <= 0 || door.HeightMm <= 0)
                    return (Status.InvalidData, null, null);

            ids.Clear();
            var ordered = new List<Crate>();
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || !ids.Add(crate.Id) ||
                    crate.WidthMm <= 0 || crate.DepthMm <= 0 || crate.HeightMm <= 0)
                    return (Status.InvalidData, null, null);
                ordered.Add(crate);
            }
            ordered.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

            var plan = new List<Passage>();
            Passage first = null;
            foreach (var crate in ordered)
            {
                var passage = Trace(crate, route);
                plan.Add(passage);
                if (passage.BlockedAt != null &&
                    (first == null || passage.Facings.Count < first.Facings.Count))
                    first = passage;
            }
            return (first == null ? Status.Ready : Status.Blocked, plan.AsReadOnly(), first);
        }

        private static Passage Trace(Crate crate, IReadOnlyList<Opening> route)
        {
            var steps = new List<Facing>();
            while (steps.Count < route.Count)
            {
                // Intersect feasible facings until the next turn. Compare directly
                // in mm so even int.MaxValue needs no sums or area products.
                bool width = true, depth = true;
                int start = steps.Count;
                int end = start;
                do
                {
                    var door = route[end];
                    if (crate.HeightMm > door.HeightMm) break;
                    bool w = width && crate.WidthMm <= door.WidthMm;
                    bool d = depth && crate.DepthMm <= door.WidthMm;
                    if (!w && !d) break;
                    width = w;
                    depth = d;
                    end++;
                } while (end < route.Count && !route[end].TurnBefore);

                while (steps.Count < end)
                    steps.Add(width ? Facing.WidthAcross : Facing.DepthAcross);
                if (end == start || (end < route.Count && !route[end].TurnBefore))
                    return new Passage(crate.Id, steps, route[end].Id);
            }
            return new Passage(crate.Id, steps, null);
        }
    }
}
