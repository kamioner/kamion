using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RinkBackhaul
    {
        public enum Status { InvalidData, Unknown, Incompatible, Infeasible, Planned }

        // Totals for the entire return, including loading and unloading.
        // The direct route carries no crates and earns no reward.
        public readonly struct Route
        {
            public readonly string Id;
            public readonly long DistanceM, Minutes, FuelMl, TollGr, CratesG, RewardGr;

            public Route(string id, long distanceM, long minutes, long fuelMl, long tollGr,
                long cratesG, long rewardGr)
            {
                Id = id;
                DistanceM = distanceM;
                Minutes = minutes;
                FuelMl = fuelMl;
                TollGr = tollGr;
                CratesG = cratesG;
                RewardGr = rewardGr;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && DistanceM >= 0 &&
                Minutes >= 0 && FuelMl >= 0 && TollGr >= 0 && CratesG >= 0 && RewardGr >= 0;
        }

        public readonly struct Plan
        {
            public readonly Route Selected;
            public readonly long FinishMinute, FuelGr, ProfitGr;

            internal Plan(Route route, long finish, long fuel, long profit)
            {
                Selected = route;
                FinishMinute = finish;
                FuelGr = fuel;
                ProfitGr = profit;
            }
        }

        // Use a wider exact product before converting the rounded cost to grosze.
        private static long FuelCost(Route route, long priceGrPerL) =>
            checked((long)decimal.Round((decimal)route.FuelMl * priceGrPerL / 1000m,
                0, MidpointRounding.AwayFromZero));

        public static (Status Status, Plan? Plan) Choose(CargoFit.Feature? declared,
            long startMinute, long deadlineMinute, long availableG, long priceGrPerL,
            Route direct, IReadOnlyList<Route> detours)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Status.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Status.Incompatible, null);

            if (startMinute < 0 || deadlineMinute < startMinute || availableG < 0 ||
                priceGrPerL < 0 || detours == null || !direct.Valid ||
                direct.CratesG != 0 || direct.RewardGr != 0)
                return (Status.InvalidData, null);

            try
            {
                var ids = new HashSet<string>(StringComparer.Ordinal) { direct.Id };
                long baseFuel = FuelCost(direct, priceGrPerL);
                long finish = checked(startMinute + direct.Minutes);
                Plan? best = null;
                if (finish <= deadlineMinute)
                    best = new Plan(direct, finish, baseFuel, 0);

                foreach (Route route in detours)
                {
                    if (!route.Valid || route.CratesG == 0 || !ids.Add(route.Id))
                        return (Status.InvalidData, null);

                    long end = checked(startMinute + route.Minutes);
                    long fuel = FuelCost(route, priceGrPerL);
                    long profit = checked((long)((decimal)route.RewardGr -
                        (fuel - baseFuel) - (route.TollGr - direct.TollGr)));
                    if (end > deadlineMinute || route.CratesG > availableG || profit <= 0)
                        continue;

                    if (!best.HasValue || profit > best.Value.ProfitGr ||
                        (profit == best.Value.ProfitGr &&
                         string.CompareOrdinal(route.Id, best.Value.Selected.Id) < 0))
                        best = new Plan(route, end, fuel, profit);
                }

                return best.HasValue ? (Status.Planned, best) : (Status.Infeasible, null);
            }
            catch (OverflowException)
            {
                return (Status.InvalidData, null);
            }
        }
    }
}
