using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PalletStackHeight
    {
        public readonly struct Measurement
        {
            public readonly long HeightMm;
            public readonly long FreeHeightMm;
            public bool TooHigh => FreeHeightMm < 0;

            internal Measurement(long heightMm, long freeHeightMm)
            {
                HeightMm = heightMm;
                FreeHeightMm = freeHeightMm;
            }
        }

        // Each piece is one layer. A negative margin is the excess after reserving clearance.
        public static (CargoFit.Verdict Status, IReadOnlyDictionary<string, Measurement> Stacks) Check(
            CargoFit.Feature? declared, int interiorHeightMm, int topClearanceMm, int spacerMm,
            IReadOnlyList<(string StackId, int GrossHeightMm)> pieces)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var stacks = new Dictionary<string, Measurement>(StringComparer.Ordinal);
            if (status != CargoFit.Verdict.Compatible) return (status, stacks);

            if (interiorHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(interiorHeightMm));
            if (topClearanceMm < 0) throw new ArgumentOutOfRangeException(nameof(topClearanceMm));
            if (spacerMm < 0) throw new ArgumentOutOfRangeException(nameof(spacerMm));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));

            long usableMm = (long)interiorHeightMm - topClearanceMm;
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                if (string.IsNullOrWhiteSpace(piece.StackId) || piece.GrossHeightMm <= 0)
                    throw new ArgumentException($"Invalid stack ID or gross height at index {i}.", nameof(pieces));

                long heightMm = piece.GrossHeightMm;
                if (stacks.TryGetValue(piece.StackId, out var previous))
                    heightMm = checked(previous.HeightMm + spacerMm + heightMm);

                stacks[piece.StackId] = new Measurement(heightMm, checked(usableMm - heightMm));
            }
            return (status, stacks);
        }
    }
}
