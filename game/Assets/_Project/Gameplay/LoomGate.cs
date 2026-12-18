using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomGate
    {
        public enum Orientation { Original, QuarterTurn }

        public readonly struct Opening
        {
            public readonly string Id;
            public readonly int WidthMm;
            public readonly int HeightMm;

            public Opening(string id, int widthMm, int heightMm)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
            }
        }

        public readonly struct Passage
        {
            public readonly Orientation Position;
            public readonly string FirstObstacleId;
            public bool Fits => FirstObstacleId == null;

            internal Passage(Orientation position, string firstObstacleId)
            {
                Position = position;
                FirstObstacleId = firstObstacleId;
            }
        }

        // Dimensions include the pallet and crate. Each allowed position stays fixed
        // throughout the route. A null result means CargoFit prevented evaluation.
        public static (CargoFit.Verdict Status, IReadOnlyList<Passage> Results) Check(
            CargoFit.Feature? declared, int widthMm, int depthMm, int heightMm,
            int sideClearanceMm, int topClearanceMm, bool allowTurn, IReadOnlyList<Opening> openings)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (depthMm <= 0) throw new ArgumentOutOfRangeException(nameof(depthMm));
            if (heightMm <= 0) throw new ArgumentOutOfRangeException(nameof(heightMm));
            if (sideClearanceMm < 0) throw new ArgumentOutOfRangeException(nameof(sideClearanceMm));
            if (topClearanceMm < 0) throw new ArgumentOutOfRangeException(nameof(topClearanceMm));
            if (openings == null) throw new ArgumentNullException(nameof(openings));
            if (openings.Count == 0) throw new ArgumentException("Empty route.", nameof(openings));

            // Widen before arithmetic so even maximal int inputs compare exactly.
            long sides = 2L * sideClearanceMm;
            long requiredHeight = (long)heightMm + topClearanceMm;
            string original = null, turned = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var opening in openings)
            {
                // Validate the entire route even after both positions are blocked.
                if (string.IsNullOrWhiteSpace(opening.Id) || !ids.Add(opening.Id))
                    throw new ArgumentException("Missing or duplicate opening ID.", nameof(openings));
                if (opening.WidthMm <= 0 || opening.HeightMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(openings));

                bool tooLow = requiredHeight > opening.HeightMm;
                if (original == null && (tooLow || widthMm + sides > opening.WidthMm))
                    original = opening.Id;
                if (allowTurn && turned == null && (tooLow || depthMm + sides > opening.WidthMm))
                    turned = opening.Id;
            }

            var results = new Passage[allowTurn ? 2 : 1];
            results[0] = new Passage(Orientation.Original, original);
            if (allowTurn) results[1] = new Passage(Orientation.QuarterTurn, turned);
            return (fit.Status, Array.AsReadOnly(results));
        }
    }
}
