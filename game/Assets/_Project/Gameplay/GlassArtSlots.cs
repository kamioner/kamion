using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GlassArtSlots
    {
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

        public readonly struct Layout
        {
            public readonly long OccupiedMm;
            public readonly string FirstOverLimitId;
            public bool Fits => FirstOverLimitId == null;

            internal Layout(long occupiedMm, string firstOverLimitId)
            {
                OccupiedMm = occupiedMm;
                FirstOverLimitId = firstOverLimitId;
            }
        }

        // Compatible with no layout means invalid input. Each entry defines one physical pane.
        public static (CargoFit.Verdict Status, Layout? Plan) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Pane> panes,
            int limitMm, int spacerMm, int endGuardMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);
            if (panes == null || limitMm < 0 || spacerMm < 0 || endGuardMm < 0)
                return (status, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            long occupied = 0;
            string firstOver = null;
            for (int i = 0; i < panes.Count; i++)
            {
                Pane pane = panes[i];
                if (string.IsNullOrWhiteSpace(pane.Id) || !ids.Add(pane.Id) || pane.ThicknessMm <= 0)
                    return (status, null);

                // At most (2 * Count + 1) int-sized terms, so the sum fits in Int64.
                occupied += i == 0 ? 2L * endGuardMm : spacerMm;
                occupied += pane.ThicknessMm;
                if (occupied > limitMm && firstOver == null)
                    firstOver = pane.Id;
            }

            return (status, new Layout(occupied, firstOver));
        }
    }
}
