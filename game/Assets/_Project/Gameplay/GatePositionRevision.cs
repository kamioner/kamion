using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Compares complete waypoint snapshots. Common and Removed follow the old
    /// order, Added follows the new order. All deltas are new minus old, in metres.</summary>
    public sealed class GatePositionRevision
    {
        public readonly struct Shift
        {
            public readonly GateWaypoint Before;
            public readonly GateWaypoint After;
            public readonly double East;
            public readonly double North;
            public readonly double Height;
            public readonly double HorizontalDistance;

            internal Shift(GateWaypoint before, GateWaypoint after)
            {
                Before = before;
                After = after;
                East = after.GlobalPosition.East - before.GlobalPosition.East;
                North = after.GlobalPosition.North - before.GlobalPosition.North;
                Height = after.GlobalPosition.Height - before.GlobalPosition.Height;

                // Scale before squaring to avoid overflow for large finite coordinates.
                double scale = Math.Max(Math.Abs(East), Math.Abs(North));
                double ratio = scale == 0 ? 0 : Math.Min(Math.Abs(East), Math.Abs(North)) / scale;
                HorizontalDistance = scale * Math.Sqrt(1 + ratio * ratio);
                if (double.IsInfinity(Height) || double.IsInfinity(HorizontalDistance) ||
                    double.IsNaN(HorizontalDistance))
                    throw new OverflowException("Gate displacement exceeds the finite range.");
            }
        }

        public IReadOnlyList<Shift> Common { get; }
        public IReadOnlyList<GateWaypoint> Added { get; }
        public IReadOnlyList<GateWaypoint> Removed { get; }

        private GatePositionRevision(List<Shift> common, List<GateWaypoint> added, List<GateWaypoint> removed)
        {
            Common = common.AsReadOnly();
            Added = added.AsReadOnly();
            Removed = removed.AsReadOnly();
        }

        public static GatePositionRevision Compare(IReadOnlyList<GateWaypoint> before,
            IReadOnlyList<GateWaypoint> after)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (after == null) throw new ArgumentNullException(nameof(after));

            // ValueTuple uses ordinal string equality, as in CompanyDirectory.
            var current = new Dictionary<(string, string, string), GateWaypoint>();
            foreach (var point in after)
                if (!current.TryAdd(Key(point, nameof(after)), point))
                    throw new ArgumentException("Duplicate gate key.", nameof(after));

            var previous = new HashSet<(string, string, string)>();
            var common = new List<Shift>();
            var removed = new List<GateWaypoint>();
            var added = new List<GateWaypoint>();
            foreach (var point in before)
            {
                var key = Key(point, nameof(before));
                if (!previous.Add(key))
                    throw new ArgumentException("Duplicate gate key.", nameof(before));
                if (current.TryGetValue(key, out var updated))
                    common.Add(new Shift(point, updated));
                else
                    removed.Add(point);
            }
            foreach (var point in after)
                if (!previous.Contains(Key(point, nameof(after))))
                    added.Add(point);

            return new GatePositionRevision(common, added, removed);
        }

        static (string, string, string) Key(GateWaypoint point, string parameter)
        {
            if (point == null) throw new ArgumentException("Missing waypoint.", parameter);
            return (point.RegionId, point.CompanyId, point.GateId);
        }
    }
}
