using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneDoorRoute
    {
        public readonly struct Passage
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm;
            public readonly bool BayBefore;

            public Passage(string id, int widthMm, int heightMm, bool bayBefore = false)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                BayBefore = bayBefore;
            }
        }

        // Invalid route data throws only after the pallet declaration is accepted.
        public static (CargoFit.Verdict Status, int? QuarterTurns, string FirstBlockedId) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm, int heightMm,
            IReadOnlyList<Passage> passages)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null, null);

            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (depthMm <= 0) throw new ArgumentOutOfRangeException(nameof(depthMm));
            if (heightMm <= 0) throw new ArgumentOutOfRangeException(nameof(heightMm));
            if (passages == null) throw new ArgumentNullException(nameof(passages));
            if (passages.Count == 0) throw new ArgumentException("Empty route.", nameof(passages));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < passages.Count; i++)
            {
                Passage door = passages[i];
                if (string.IsNullOrWhiteSpace(door.Id) || !ids.Add(door.Id))
                    throw new ArgumentException("Missing or duplicate passage ID.", nameof(passages));
                if (door.WidthMm <= 0 || door.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(passages));
            }

            // Both orientations are available at the start. With width-only limits
            // the narrower one never loses feasibility, so a bay cannot improve
            // on a single turn at the start. No turn inside the route is needed.
            int turns = 0;
            int narrow = Math.Min(widthMm, depthMm);
            for (int i = 0; i < passages.Count; i++)
            {
                Passage door = passages[i];
                if (door.HeightMm < heightMm || door.WidthMm < narrow)
                    return (status, null, door.Id);
                if (door.WidthMm < widthMm) turns = 1;
            }
            return (status, turns, null);
        }
    }
}
