using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressTrayStack
    {
        public readonly struct Tray
        {
            public readonly string Id;
            public readonly long HeightMm, MassG, MaxAboveG;

            public Tray(string id, long heightMm, long massG, long maxAboveG)
            {
                Id = id;
                HeightMm = heightMm;
                MassG = massG;
                MaxAboveG = maxAboveG;
            }
        }

        public sealed class Plan
        {
            public long HeightExcessMm { get; }
            public IReadOnlyList<(string TrayId, long ExcessG)> Overloads { get; }
            public bool Fits => HeightExcessMm == 0 && Overloads.Count == 0;

            internal Plan(long heightExcessMm, List<(string, long)> overloads)
            {
                HeightExcessMm = heightExcessMm;
                Overloads = overloads.AsReadOnly();
            }
        }

        // Invalid data throws ArgumentException. A valid but infeasible stack returns all excesses.
        public static (CargoFit.Verdict Status, Plan Plan) Check(
            CargoFit.Feature? declared, long innerHeightMm, IReadOnlyList<Tray> bottomToTop)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (innerHeightMm <= 0) throw new ArgumentOutOfRangeException(nameof(innerHeightMm));
            if (bottomToTop == null) throw new ArgumentNullException(nameof(bottomToTop));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var overloads = new List<(string, long)>();
            long height = 0, above = 0;
            for (int i = bottomToTop.Count - 1; i >= 0; i--)
            {
                Tray tray = bottomToTop[i];
                if (string.IsNullOrWhiteSpace(tray.Id) || !ids.Add(tray.Id))
                    throw new ArgumentException("Expected unique nonblank tray IDs.", nameof(bottomToTop));
                if (tray.HeightMm <= 0 || tray.MassG <= 0 || tray.MaxAboveG < 0)
                    throw new ArgumentOutOfRangeException(nameof(bottomToTop));
                if (tray.HeightMm > long.MaxValue - height || tray.MassG > long.MaxValue - above)
                    throw new ArgumentException("Stack totals exceed Int64.", nameof(bottomToTop));

                if (above > tray.MaxAboveG) overloads.Add((tray.Id, above - tray.MaxAboveG));
                above += tray.MassG;
                height += tray.HeightMm;
            }

            overloads.Reverse();
            return (fit.Status, new Plan(Math.Max(0, height - innerHeightMm), overloads));
        }
    }
}
