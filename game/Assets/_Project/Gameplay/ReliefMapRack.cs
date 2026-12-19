using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReliefMapRack
    {
        public enum Outcome { Skipped, InvalidData, Infeasible, Packed }

        public readonly struct Panel
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly long ThicknessMm;

            public Panel(string id, long massG, long thicknessMm)
            {
                Id = id;
                MassG = massG;
                ThicknessMm = thicknessMm;
            }
        }

        // Zero-based range [Start, EndExclusive).
        public readonly struct Cassette
        {
            public readonly int Start, EndExclusive;
            public readonly long FreeMassG, FreeThicknessMm;

            internal Cassette(int start, int endExclusive, long freeMassG, long freeThicknessMm)
            {
                Start = start;
                EndExclusive = endExclusive;
                FreeMassG = freeMassG;
                FreeThicknessMm = freeThicknessMm;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Cassette> Cassettes)
            Pack(CargoFit.Feature? declared, IReadOnlyList<Panel> panels, long maxMassG, long maxThicknessMm)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<Cassette>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, empty);
            if (panels == null || maxMassG <= 0 || maxThicknessMm <= 0)
                return (fit, Outcome.InvalidData, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            bool oversized = false;
            foreach (var panel in panels)
            {
                if (string.IsNullOrWhiteSpace(panel.Id) || !ids.Add(panel.Id) ||
                    panel.MassG <= 0 || panel.ThicknessMm <= 0)
                    return (fit, Outcome.InvalidData, empty);
                oversized |= panel.MassG > maxMassG || panel.ThicknessMm > maxThicknessMm;
            }
            if (oversized)
                return (fit, Outcome.Infeasible, empty);

            // With positive sizes, extending the first group to its longest feasible
            // prefix can only shorten or remove later groups. Repeat on the suffix.
            var result = new List<Cassette>();
            int start = 0;
            long freeG = maxMassG, freeMm = maxThicknessMm;
            for (int i = 0; i < panels.Count; i++)
            {
                var panel = panels[i];
                if (panel.MassG > freeG || panel.ThicknessMm > freeMm)
                {
                    result.Add(new Cassette(start, i, freeG, freeMm));
                    start = i;
                    freeG = maxMassG;
                    freeMm = maxThicknessMm;
                }
                freeG -= panel.MassG;
                freeMm -= panel.ThicknessMm;
            }
            if (start < panels.Count)
                result.Add(new Cassette(start, panels.Count, freeG, freeMm));
            return (fit, Outcome.Packed, result.AsReadOnly());
        }
    }
}
