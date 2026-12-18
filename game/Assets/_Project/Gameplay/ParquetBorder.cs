using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetBorder
    {
        public enum Status { Unknown, Incompatible, InvalidData, InsufficientStock, Ready }

        public readonly struct Opening
        {
            public readonly string Id;
            public readonly long FromMm, ToMm;

            public Opening(string id, long fromMm, long toMm)
                => (Id, FromMm, ToMm) = (id, fromMm, toMm);
        }

        public readonly struct Wall
        {
            public readonly string Id;
            public readonly long LengthMm;
            public readonly IReadOnlyList<Opening> Openings;

            public Wall(string id, long lengthMm, params Opening[] openings)
                => (Id, LengthMm, Openings) = (id, lengthMm, openings);
        }

        public readonly struct Segment
        {
            public readonly long FromMm, ToMm, Pieces;

            internal Segment(long from, long to, long pieceMm)
            {
                FromMm = from;
                ToMm = to;
                Pieces = 1 + (to - from - 1) / pieceMm;
            }
        }

        public sealed class WallPlan
        {
            public readonly string Id;
            public readonly long NetMm;
            public readonly IReadOnlyList<Segment> Segments;

            internal WallPlan(string id, long netMm, List<Segment> segments)
                => (Id, NetMm, Segments) = (id, netMm, segments.AsReadOnly());
        }

        public sealed class Plan
        {
            public readonly IReadOnlyList<WallPlan> Walls;
            public readonly long TotalPieces;

            internal Plan(List<WallPlan> walls, long totalPieces)
                => (Walls, TotalPieces) = (walls.AsReadOnly(), totalPieces);
        }

        // Opening IDs are local to a wall. A null stock limit means purchase on demand.
        public static (Status Status, Plan Plan) Calculate(CargoFit.Feature? declared,
            IReadOnlyList<Wall> walls, long pieceMm, long? availablePieces = null)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (walls == null || walls.Count == 0 || pieceMm <= 0 || availablePieces < 0)
                return (Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var plans = new List<WallPlan>();
            long total = 0;
            foreach (var wall in walls)
            {
                if (string.IsNullOrWhiteSpace(wall.Id) || !ids.Add(wall.Id) ||
                    wall.LengthMm <= 0 || wall.Openings == null)
                    return (Status.InvalidData, null);

                var plan = PlanWall(wall, pieceMm);
                if (plan == null) return (Status.InvalidData, null);
                foreach (var segment in plan.Segments)
                {
                    if (segment.Pieces > long.MaxValue - total) return (Status.InvalidData, null);
                    total += segment.Pieces;
                }
                plans.Add(plan);
            }

            if (total > availablePieces) return (Status.InsufficientStock, null);
            plans.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (Status.Ready, new Plan(plans, total));
        }

        private static WallPlan PlanWall(Wall wall, long pieceMm)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var doors = new List<Opening>(wall.Openings);
            foreach (var door in doors)
                if (string.IsNullOrWhiteSpace(door.Id) || !ids.Add(door.Id) ||
                    door.FromMm < 0 || door.FromMm >= door.ToMm || door.ToMm > wall.LengthMm)
                    return null;

            doors.Sort((a, b) => a.FromMm != b.FromMm
                ? a.FromMm.CompareTo(b.FromMm) : string.CompareOrdinal(a.Id, b.Id));

            // Only gaps beyond the union's right edge need boards.
            var segments = new List<Segment>();
            long edge = 0;
            foreach (var door in doors)
            {
                if (door.FromMm > edge) segments.Add(new Segment(edge, door.FromMm, pieceMm));
                edge = Math.Max(edge, door.ToMm);
            }
            if (edge < wall.LengthMm) segments.Add(new Segment(edge, wall.LengthMm, pieceMm));

            long net = 0;
            foreach (var segment in segments) net += segment.ToMm - segment.FromMm;
            return new WallPlan(wall.Id, net, segments);
        }
    }
}
