using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeStack
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long MassG;
            public readonly long CapacityG;

            public Crate(string id, long massG, long capacityG)
            {
                Id = id;
                MassG = massG;
                CapacityG = capacityG;
            }
        }

        public readonly struct Load
        {
            public readonly string Id;
            public readonly long AboveG;
            public readonly long ExcessG;

            internal Load(Crate crate, long aboveG)
            {
                Id = crate.Id;
                AboveG = aboveG;
                ExcessG = Math.Max(0L, aboveG - crate.CapacityG);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Load> BottomToTop { get; }
            public IReadOnlyList<string> OverloadedIds { get; }
            public bool IsSafe => OverloadedIds.Count == 0;

            internal Report(Load[] loads, List<string> overloaded)
            {
                BottomToTop = Array.AsReadOnly(loads);
                OverloadedIds = overloaded.AsReadOnly();
            }
        }

        // CargoFit gates evaluation. Invalid stacks throw; unsafe stacks retain the full report.
        public static (CargoFit.Verdict Status, Report Result) Check(
            IReadOnlyList<Crate> bottomToTop, CargoFit.Feature? declared)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (bottomToTop == null) throw new ArgumentNullException(nameof(bottomToTop));
            if (bottomToTop.Count == 0)
                throw new ArgumentException("Empty stack.", nameof(bottomToTop));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var loads = new Load[bottomToTop.Count];
            long above = 0;
            for (int i = loads.Length - 1; i >= 0; i--)
            {
                Crate crate = bottomToTop[i];
                if (string.IsNullOrWhiteSpace(crate.Id) || crate.Id.Trim() != crate.Id ||
                    !ids.Add(crate.Id))
                    throw new ArgumentException($"Invalid or duplicate ID at index {i}.", nameof(bottomToTop));
                if (crate.MassG <= 0 || crate.CapacityG < 0)
                    throw new ArgumentOutOfRangeException(nameof(bottomToTop), $"Invalid mass or capacity at index {i}.");

                loads[i] = new Load(crate, above);
                // The bottom crate never contributes to a load above another crate.
                if (i > 0) above = checked(above + crate.MassG);
            }

            var overloaded = new List<string>();
            foreach (Load load in loads)
                if (load.ExcessG > 0) overloaded.Add(load.Id);
            return (status, new Report(loads, overloaded));
        }
    }
}
