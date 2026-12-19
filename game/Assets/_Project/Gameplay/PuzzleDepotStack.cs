using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PuzzleDepotStack
    {
        public readonly struct Box
        {
            public readonly string Id;
            public readonly int HeightMm, MassG, MaxAboveG;

            public Box(string id, int heightMm, int massG, int maxAboveG)
            {
                Id = id;
                HeightMm = heightMm;
                MassG = massG;
                MaxAboveG = maxAboveG;
            }
        }

        public enum Obstacle { None, PalletHeight, Height, Overload }

        public readonly struct Result
        {
            public readonly int Count, HeightMm;
            public readonly long BoxesMassG;
            public readonly Obstacle Stop;
            public readonly string RejectedId, OverloadedId;

            internal Result(int count, int height, long mass, Obstacle stop,
                string rejected = null, string overloaded = null)
            {
                Count = count;
                HeightMm = height;
                BoxesMassG = mass;
                Stop = stop;
                RejectedId = rejected;
                OverloadedId = overloaded;
            }
        }

        // Height includes the pallet. Invalid definitions throw even beyond the first obstruction.
        public static (CargoFit.Verdict Status, Result? Stack) Check(
            CargoFit.Feature? declared, int palletMm, int limitMm, IReadOnlyList<Box> bottomUp)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (bottomUp == null) throw new ArgumentNullException(nameof(bottomUp));
            if (palletMm <= 0) throw new ArgumentOutOfRangeException(nameof(palletMm));
            if (limitMm <= 0) throw new ArgumentOutOfRangeException(nameof(limitMm));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Box box in bottomUp)
            {
                if (string.IsNullOrWhiteSpace(box.Id) || box.Id.Trim() != box.Id || !ids.Add(box.Id))
                    throw new ArgumentException("Invalid or duplicate box ID.", nameof(bottomUp));
                if (box.HeightMm <= 0 || box.MassG <= 0 || box.MaxAboveG < 0)
                    throw new ArgumentOutOfRangeException(nameof(bottomUp));
            }

            if (palletMm > limitMm)
                return (status, new Result(0, palletMm, 0, Obstacle.PalletHeight));

            int height = palletMm;
            long mass = 0;
            long remaining = long.MaxValue;
            for (int i = 0; i < bottomUp.Count; i++)
            {
                Box next = bottomUp[i];
                // Height takes precedence if both constraints fail on the same addition.
                if (next.HeightMm > limitMm - height)
                    return (status, new Result(i, height, mass, Obstacle.Height, next.Id));
                if (next.MassG > remaining)
                {
                    // Only scan back once, to resolve simultaneous overloads by ID.
                    long above = next.MassG;
                    string failed = null;
                    for (int j = i - 1; j >= 0; j--)
                    {
                        Box lower = bottomUp[j];
                        if (above > lower.MaxAboveG &&
                            (failed == null || string.CompareOrdinal(lower.Id, failed) < 0))
                            failed = lower.Id;
                        above += lower.MassG;
                    }
                    return (status, new Result(i, height, mass, Obstacle.Overload, next.Id, failed));
                }

                height += next.HeightMm;
                mass += next.MassG; // Int32 count times Int32 mass fits in Int64.
                remaining = Math.Min(remaining - next.MassG, next.MaxAboveG);
            }
            return (status, new Result(bottomUp.Count, height, mass, Obstacle.None));
        }
    }
}
