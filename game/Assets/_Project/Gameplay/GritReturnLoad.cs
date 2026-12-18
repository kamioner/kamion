using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritReturnLoad
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, Direct, NoDepot, ViaDepot }

        // One offer per depot. Opening times and departure share a simulation epoch.
        public readonly struct Depot
        {
            public readonly string Id, MaterialId;
            public readonly long FreeKg, OpenMinute, CloseMinute, TravelMinutes, ServiceMinutes;
            public readonly long ToDepotMeters, ToGarageMeters;

            public Depot(string id, string materialId, long freeKg, long openMinute, long closeMinute,
                long travelMinutes, long serviceMinutes, long toDepotMeters, long toGarageMeters)
            {
                Id = id;
                MaterialId = materialId;
                FreeKg = freeKg;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                TravelMinutes = travelMinutes;
                ServiceMinutes = serviceMinutes;
                ToDepotMeters = toDepotMeters;
                ToGarageMeters = toGarageMeters;
            }
        }

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id.Trim() == id;

        // ExtraMeters is the signed difference from the scenario's direct route.
        public static (Outcome Status, string DepotId, long ExtraMeters) Plan(
            CargoFit.Feature? declared, string materialId, long remainingKg,
            long departureMinute, long directMeters, IReadOnlyList<Depot> depots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null, 0);
            if (fit == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null, 0);

            if (!ValidId(materialId) || remainingKg < 0 || departureMinute < 0 ||
                directMeters < 0 || depots == null)
                return (Outcome.InvalidInput, null, 0);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestExtra = 0;
            foreach (var depot in depots)
            {
                if (!ValidId(depot.Id) || !ids.Add(depot.Id) || !ValidId(depot.MaterialId) ||
                    depot.FreeKg < 0 || depot.OpenMinute < 0 || depot.CloseMinute <= depot.OpenMinute ||
                    depot.TravelMinutes < 0 || depot.ServiceMinutes < 0 ||
                    depot.ToDepotMeters < 0 || depot.ToGarageMeters < 0 ||
                    depot.ToDepotMeters > long.MaxValue - depot.ToGarageMeters ||
                    departureMinute > long.MaxValue - depot.TravelMinutes)
                    return (Outcome.InvalidInput, null, 0);

                long arrival = departureMinute + depot.TravelMinutes;
                if (arrival > long.MaxValue - depot.ServiceMinutes)
                    return (Outcome.InvalidInput, null, 0);

                if (remainingKg == 0 || depot.MaterialId != materialId || depot.FreeKg < remainingKg ||
                    arrival < depot.OpenMinute || arrival >= depot.CloseMinute ||
                    arrival + depot.ServiceMinutes > depot.CloseMinute)
                    continue;

                long extra = depot.ToDepotMeters + depot.ToGarageMeters - directMeters;
                if (bestId == null || extra < bestExtra ||
                    (extra == bestExtra && string.CompareOrdinal(depot.Id, bestId) < 0))
                {
                    bestId = depot.Id;
                    bestExtra = extra;
                }
            }

            if (remainingKg == 0) return (Outcome.Direct, null, 0);
            if (bestId == null) return (Outcome.NoDepot, null, 0);
            return (Outcome.ViaDepot, bestId, bestExtra);
        }
    }
}
