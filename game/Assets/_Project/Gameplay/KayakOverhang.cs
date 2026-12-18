using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakOverhang
    {
        public readonly struct Part
        {
            public readonly string Id;
            public readonly int LeftMm, RightMm;

            public Part(string id, int leftMm, int rightMm)
            {
                Id = id;
                LeftMm = leftMm;
                RightMm = rightMm;
            }
        }

        public readonly struct ShiftRange
        {
            public readonly long MinMm, MaxMm;
            public bool IsEmpty => MinMm > MaxMm;
            public bool Contains(long shiftMm) => MinMm <= shiftMm && shiftMm <= MaxMm;

            internal ShiftRange(long minMm, long maxMm)
            {
                MinMm = minMm;
                MaxMm = maxMm;
            }
        }

        // All coordinates share one origin. A positive shift moves every part right.
        // Null means the vehicle was not cleared. An empty range means no shift fits.
        public static (CargoFit.Verdict Status, ShiftRange? Plan) Check(
            CargoFit.Feature? declared, int leftWallMm, int rightWallMm,
            int leftClearanceMm, int rightClearanceMm, Part rack, IReadOnlyList<Part> hulls)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (leftWallMm >= rightWallMm) throw new ArgumentOutOfRangeException(nameof(rightWallMm));
            if (leftClearanceMm < 0) throw new ArgumentOutOfRangeException(nameof(leftClearanceMm));
            if (rightClearanceMm < 0) throw new ArgumentOutOfRangeException(nameof(rightClearanceMm));
            if (hulls == null) throw new ArgumentNullException(nameof(hulls));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Validate(rack, nameof(rack));
            int left = rack.LeftMm, right = rack.RightMm;
            foreach (var hull in hulls)
            {
                Validate(hull, nameof(hulls));
                left = Math.Min(left, hull.LeftMm);
                right = Math.Max(right, hull.RightMm);
            }

            // Only the two outer ends constrain a rigid translation. Widen before arithmetic.
            return (status, new ShiftRange(
                (long)leftWallMm + leftClearanceMm - left,
                (long)rightWallMm - rightClearanceMm - right));

            void Validate(Part part, string parameter)
            {
                if (string.IsNullOrWhiteSpace(part.Id) || !ids.Add(part.Id))
                    throw new ArgumentException("Part IDs must be nonblank and unique.", parameter);
                if (part.LeftMm >= part.RightMm)
                    throw new ArgumentException("A part must have positive length.", parameter);
            }
        }
    }
}
