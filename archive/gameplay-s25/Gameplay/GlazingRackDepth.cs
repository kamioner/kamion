using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlazingRackDepth
    {
        public enum Status { InvalidInput, Unknown, Incompatible, NoFit, Fit }

        public readonly struct Pane
        {
            public readonly string Id;
            public readonly int ThicknessMm;

            public Pane(string id, int thicknessMm)
            {
                Id = id;
                ThicknessMm = thicknessMm;
            }
        }

        // Only a consecutive prefix can be loaded. Validate even the unloaded suffix.
        public static (Status Status, (int Count, int FreeMm)? Plan) Calculate(
            int depthMm, int spacerMm, IReadOnlyList<Pane> panes, CargoFit.Feature? declared)
        {
            if (depthMm <= 0 || spacerMm < 0 || panes == null || panes.Count <= 0)
                return (Status.InvalidInput, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            int free = depthMm;
            int count = 0;
            for (int i = 0; i < panes.Count; i++)
            {
                Pane pane = panes[i];
                if (string.IsNullOrWhiteSpace(pane.Id) || !ids.Add(pane.Id) || pane.ThicknessMm <= 0)
                    return (Status.InvalidInput, null);

                if (i != count) continue;
                long needed = (long)pane.ThicknessMm + (i == 0 ? 0 : spacerMm);
                if (needed > free) continue;
                free -= (int)needed;
                count++;
            }

            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (verdict == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);
            if (count == 0) return (Status.NoFit, null);
            return (Status.Fit, (count, free));
        }
    }
}
