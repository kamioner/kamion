using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingGateFit
    {
        public readonly struct Gate
        {
            public readonly string Id;
            public readonly long? WidthMm;
            public readonly long? HeightMm;
            public readonly long ApproachMm;
            public readonly bool Open;

            public Gate(string id, long? widthMm, long? heightMm, long approachMm, bool open)
            {
                Id = id;
                WidthMm = widthMm;
                HeightMm = heightMm;
                ApproachMm = approachMm;
                Open = open;
            }
        }

        public enum Outcome { Fits, MissingMeasurement, TooTight, NoOpenGate }

        public static (CargoFit.Verdict Status, Outcome? Result, Gate? Selected) Check(
            CargoFit.Feature? declared, long loadedWidthMm, long loadedHeightMm,
            long sideMarginMm, long topMarginMm, IReadOnlyList<Gate> gates)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (cargo.Status != CargoFit.Verdict.Compatible)
                return (cargo.Status, null, null);

            if (gates == null) throw new ArgumentNullException(nameof(gates));
            if (loadedWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(loadedWidthMm));
            if (loadedHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(loadedHeightMm));
            if (sideMarginMm < 0) throw new ArgumentOutOfRangeException(nameof(sideMarginMm));
            if (topMarginMm < 0) throw new ArgumentOutOfRangeException(nameof(topMarginMm));

            long width = checked(loadedWidthMm + 2 * sideMarginMm);
            long height = checked(loadedHeightMm + topMarginMm);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Gate? best = null;
            bool anyOpen = false;
            bool missing = false;
            foreach (Gate gate in gates)
            {
                if (string.IsNullOrWhiteSpace(gate.Id) || !ids.Add(gate.Id))
                    throw new ArgumentException("Gate IDs must be nonblank and unique.", nameof(gates));
                if (gate.WidthMm <= 0 || gate.HeightMm <= 0 || gate.ApproachMm < 0)
                    throw new ArgumentOutOfRangeException(nameof(gates), gate.Id);

                if (!gate.Open) continue;
                anyOpen = true;
                // One known obstruction rules out the gate even if the other axis is unknown.
                if (gate.WidthMm < width || gate.HeightMm < height) continue;
                if (!gate.WidthMm.HasValue || !gate.HeightMm.HasValue)
                {
                    missing = true;
                    continue;
                }

                if (!best.HasValue || gate.ApproachMm < best.Value.ApproachMm ||
                    (gate.ApproachMm == best.Value.ApproachMm &&
                     string.CompareOrdinal(gate.Id, best.Value.Id) < 0))
                    best = gate;
            }

            if (best.HasValue) return (cargo.Status, Outcome.Fits, best);
            if (missing) return (cargo.Status, Outcome.MissingMeasurement, null);
            return (cargo.Status, anyOpen ? Outcome.TooTight : Outcome.NoOpenGate, null);
        }
    }
}
