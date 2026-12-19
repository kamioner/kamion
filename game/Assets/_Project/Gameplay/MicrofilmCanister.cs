using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmCanister
    {
        public readonly struct Canister
        {
            public readonly string Id;
            public readonly int InnerDiameterMm;
            public readonly int DepthMm;

            public Canister(string id, int innerDiameterMm, int depthMm)
            {
                Id = id;
                InnerDiameterMm = innerDiameterMm;
                DepthMm = depthMm;
            }
        }

        public enum Outcome { InvalidData, NoFit, Selected }

        // Brak wyniku doboru oznacza, ?e CargoFit nie dopu?ci? operacji.
        public static (CargoFit.Verdict Verdict, Outcome? Result, string CanisterId) Select(
            CargoFit.Feature? declared, int reelDiameterMm, int reelWidthMm,
            int clearancePerSideMm, IReadOnlyList<Canister> canisters)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null, null);

            if (reelDiameterMm <= 0 || reelWidthMm <= 0 || clearancePerSideMm < 0 || canisters == null)
                return (verdict, Outcome.InvalidData, null);

            long allowance = 2L * clearancePerSideMm;
            long minDiameter = reelDiameterMm + allowance;
            long minDepth = reelWidthMm + allowance;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Canister? best = null;
            foreach (var item in canisters)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                    item.InnerDiameterMm <= 0 || item.DepthMm <= 0)
                    return (verdict, Outcome.InvalidData, null);

                if (item.InnerDiameterMm < minDiameter || item.DepthMm < minDepth)
                    continue;

                if (!best.HasValue || IsPreferred(item, best.Value))
                    best = item;
            }

            return (verdict, best.HasValue ? Outcome.Selected : Outcome.NoFit, best?.Id);
        }

        private static bool IsPreferred(Canister candidate, Canister current)
        {
            if (candidate.InnerDiameterMm != current.InnerDiameterMm)
                return candidate.InnerDiameterMm < current.InnerDiameterMm;
            if (candidate.DepthMm != current.DepthMm)
                return candidate.DepthMm < current.DepthMm;
            return string.CompareOrdinal(candidate.Id, current.Id) < 0;
        }
    }
}
