using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileDoor
    {
        [Flags]
        public enum Orientation { None = 0, Original = 1, Rotated90 = 2 }

        // X and Y are horizontal clearances. Height is always vertical.
        public readonly struct Dimensions
        {
            public readonly string Id;
            public readonly int Xmm, Ymm, HeightMm;

            public Dimensions(string id, int xMm, int yMm, int heightMm)
            {
                Id = id;
                Xmm = xMm;
                Ymm = yMm;
                HeightMm = heightMm;
            }

            internal void Validate(string parameter)
            {
                if (string.IsNullOrWhiteSpace(Id) || Id != Id.Trim())
                    throw new ArgumentException("Expected a nonblank, trimmed ID.", parameter);
                if (Xmm <= 0 || Ymm <= 0 || HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Dimensions must be positive in mm.");
            }
        }

        // Null means geometry was not evaluated. None means a valid but blocked route.
        public static (CargoFit.Verdict Status, Orientation? Allowed) Check(
            CargoFit.Feature? declared, Dimensions crate, IReadOnlyList<Dimensions> openings)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            crate.Validate(nameof(crate));
            if (openings == null) throw new ArgumentNullException(nameof(openings));
            if (openings.Count == 0) throw new ArgumentException("Empty route.", nameof(openings));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var allowed = Orientation.Original | Orientation.Rotated90;
            foreach (var opening in openings)
            {
                // Validate the entire route even after losing both orientations.
                opening.Validate(nameof(openings));
                if (!ids.Add(opening.Id))
                    throw new ArgumentException("Duplicate opening ID.", nameof(openings));

                if (crate.HeightMm > opening.HeightMm)
                    allowed = Orientation.None;
                if (crate.Xmm > opening.Xmm || crate.Ymm > opening.Ymm)
                    allowed &= ~Orientation.Original;
                if (crate.Ymm > opening.Xmm || crate.Xmm > opening.Ymm)
                    allowed &= ~Orientation.Rotated90;
            }
            return (status, allowed);
        }
    }
}
