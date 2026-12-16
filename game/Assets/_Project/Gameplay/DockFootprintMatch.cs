using System;
using System.Collections.Generic;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    /// <summary>Snapshot for both dispatch views. IDs use ordinal comparison.</summary>
    public sealed class DockFootprintMatch
    {
        public enum MatchKind { None, Unique, Overlap }
        public enum Assignment { Missing, UnknownId, Unmatched, Ambiguous, Confirmed }

        public IReadOnlyList<string> MatchingIds { get; }
        public MatchKind Kind => MatchingIds.Count == 0 ? MatchKind.None :
            MatchingIds.Count == 1 ? MatchKind.Unique : MatchKind.Overlap;
        public Assignment AssignedDock { get; }

        private DockFootprintMatch(List<string> matches, Assignment assignment)
        {
            MatchingIds = matches.AsReadOnly();
            AssignedDock = assignment;
        }

        /// <summary>Metres, yaw in radians from +Z towards +X, tolerance per edge.
        /// Null assignment is allowed. Invalid inputs throw ArgumentException so a bad
        /// candidate cannot silently turn an overlap into a unique match.</summary>
        public static DockFootprintMatch Evaluate(
            IReadOnlyList<(string Id, Footprint Area)> docks, Footprint trailer,
            double tolerance, string assignedId)
        {
            if (docks == null) throw new ArgumentNullException(nameof(docks));
            if (!Valid(trailer)) throw new ArgumentException("Invalid trailer footprint.", nameof(trailer));
            if (!Finite(tolerance) || tolerance < 0) throw new ArgumentOutOfRangeException(nameof(tolerance));
            if (assignedId != null && string.IsNullOrWhiteSpace(assignedId))
                throw new ArgumentException("Blank assignment ID.", nameof(assignedId));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var matches = new List<string>();
            for (int i = 0; i < docks.Count; i++)
            {
                var (id, area) = docks[i];
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                    throw new ArgumentException($"Missing or duplicate dock ID at index {i}.", nameof(docks));
                if (!Valid(area) || !Finite(area.Width + area.Length + tolerance))
                    throw new ArgumentException($"Invalid dock footprint at index {i}.", nameof(docks));
                if (DockEnvelope.Fits(area, trailer, tolerance))
                    matches.Add(id);
            }

            var assignment = assignedId == null ? Assignment.Missing :
                !seen.Contains(assignedId) ? Assignment.UnknownId :
                !matches.Contains(assignedId) ? Assignment.Unmatched :
                matches.Count > 1 ? Assignment.Ambiguous : Assignment.Confirmed;
            return new DockFootprintMatch(matches, assignment);
        }

        private static bool Valid(Footprint f) =>
            Finite(f.X) && Finite(f.Z) && Finite(f.Yaw) &&
            Finite(f.Width) && f.Width > 0 && Finite(f.Length) && f.Length > 0;

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
