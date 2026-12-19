using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BowlingReturnUnit
    {
        public enum Outcome { CargoBlocked, InvalidData, NoMatch, Selected }

        public sealed class Unit
        {
            public string Id { get; }
            public string LaneInterface { get; }
            public int MinMm { get; }
            public int MaxMm { get; }
            public long PriceGrosze { get; }

            public Unit(string id, string laneInterface, int minMm, int maxMm, long priceGrosze)
            {
                Id = id;
                LaneInterface = laneInterface;
                MinMm = minMm;
                MaxMm = maxMm;
                PriceGrosze = priceGrosze;
            }
        }

        // Diameter ranges are closed. Only Selected carries a unit.
        public static (CargoFit.Verdict Cargo, Outcome Status, Unit Choice) Select(
            CargoFit.Feature? declared, string laneInterface, int minMm, int maxMm,
            IEnumerable<Unit> catalog)
        {
            var cargo = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (cargo != CargoFit.Verdict.Compatible)
                return (cargo, Outcome.CargoBlocked, null);

            if (catalog == null || string.IsNullOrWhiteSpace(laneInterface) ||
                minMm <= 0 || maxMm < minMm)
                return (cargo, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Unit best = null;
            foreach (var unit in catalog)
            {
                if (unit == null || string.IsNullOrWhiteSpace(unit.Id) || !ids.Add(unit.Id) ||
                    string.IsNullOrWhiteSpace(unit.LaneInterface) || unit.MinMm <= 0 ||
                    unit.MaxMm < unit.MinMm || unit.PriceGrosze < 0)
                    return (cargo, Outcome.InvalidData, null);

                if (unit.LaneInterface != laneInterface || unit.MinMm > minMm || unit.MaxMm < maxMm)
                    continue;

                if (best == null || unit.PriceGrosze < best.PriceGrosze ||
                    (unit.PriceGrosze == best.PriceGrosze && string.CompareOrdinal(unit.Id, best.Id) < 0))
                    best = unit;
            }

            return (cargo, best == null ? Outcome.NoMatch : Outcome.Selected, best);
        }
    }
}
