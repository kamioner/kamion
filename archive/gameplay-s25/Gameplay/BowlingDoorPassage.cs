using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingDoorPassage
    {
        public readonly struct Crate
        {
            public readonly int WidthMm, DepthMm, HeightMm;

            public Crate(int widthMm, int depthMm, int heightMm)
            {
                WidthMm = widthMm;
                DepthMm = depthMm;
                HeightMm = heightMm;
            }
        }

        public readonly struct Door
        {
            public readonly string Id;
            public readonly int WidthMm, HeightMm;

            public Door(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public enum Outcome { Straight, RotateBeforeEntry, TooLow, TooNarrow }

        public readonly struct Passage
        {
            public readonly Outcome Outcome;
            public readonly string BlockingDoorId;

            internal Passage(Outcome outcome, string blockingDoorId = null)
            {
                Outcome = outcome;
                BlockingDoorId = blockingDoorId;
            }
        }

        // Width faces the opening initially. Only a quarter turn before the first door is allowed.
        public static (CargoFit.Verdict Status, Passage? Result) Check(
            CargoFit.Feature? declared, Crate crate, IReadOnlyList<Door> doors,
            int clearancePerSideMm, int overheadMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (crate.WidthMm <= 0 || crate.DepthMm <= 0 || crate.HeightMm <= 0)
                throw new ArgumentOutOfRangeException(nameof(crate));
            if (clearancePerSideMm < 0)
                throw new ArgumentOutOfRangeException(nameof(clearancePerSideMm));
            if (overheadMm < 0)
                throw new ArgumentOutOfRangeException(nameof(overheadMm));
            if (doors == null)
                throw new ArgumentNullException(nameof(doors));
            if (doors.Count == 0)
                throw new ArgumentException("At least one door is required.", nameof(doors));

            long straightWidth = crate.WidthMm + 2L * clearancePerSideMm;
            long rotatedWidth = crate.DepthMm + 2L * clearancePerSideMm;
            long height = (long)crate.HeightMm + overheadMm;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool straight = true, rotated = true;
            Passage? blocker = null;
            foreach (var door in doors)
            {
                if (string.IsNullOrWhiteSpace(door.Id) || !ids.Add(door.Id))
                    throw new ArgumentException("Door IDs must be nonblank and unique.", nameof(doors));
                if (door.WidthMm <= 0 || door.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(doors));

                // Validate the entire route even after the first obstruction.
                if (blocker.HasValue)
                    continue;
                straight &= door.WidthMm >= straightWidth;
                rotated &= door.WidthMm >= rotatedWidth;
                if (door.HeightMm < height)
                    blocker = new Passage(Outcome.TooLow, door.Id);
                else if (!straight && !rotated)
                    blocker = new Passage(Outcome.TooNarrow, door.Id);
            }

            return (status, blocker ?? new Passage(straight ? Outcome.Straight : Outcome.RotateBeforeEntry));
        }
    }
}
