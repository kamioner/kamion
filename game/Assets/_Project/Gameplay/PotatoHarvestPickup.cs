using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoHarvestPickup
    {
        public enum Status { Unknown, Incompatible, InvalidData, OverPickup, NoFullPallet, Ready }

        public readonly struct Mass
        {
            public readonly string PlotId;
            public readonly long Kg;

            public Mass(string plotId, long kg)
            {
                PlotId = plotId;
                Kg = kg;
            }
        }

        public readonly struct Balance
        {
            public readonly string PlotId;
            public readonly long FullPallets;
            public readonly long RemainderKg;
            public bool Ready => FullPallets > 0;

            internal Balance(string plotId, long remainingKg, long capacityKg)
            {
                PlotId = plotId;
                FullPallets = remainingKg / capacityKg;
                RemainderKg = remainingKg % capacityKg;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string ErrorPlotId;
            public readonly IReadOnlyList<Balance> Plots;

            internal Result(Status state, string errorPlotId = null, Balance[] plots = null)
            {
                State = state;
                ErrorPlotId = errorPlotId;
                Plots = plots ?? Array.Empty<Balance>();
            }
        }

        // One daily total per plot. Pickup events may repeat, including identical weights.
        public static Result Evaluate(CargoFit.Feature? declared, long capacityKg,
            IReadOnlyList<Mass> harvest, IReadOnlyList<Mass> pickups)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Status.Incompatible : Status.Unknown);

            if (capacityKg <= 0 || harvest == null || pickups == null)
                return new Result(Status.InvalidData);

            var remaining = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var plot in harvest)
            {
                if (string.IsNullOrWhiteSpace(plot.PlotId) || plot.Kg < 0 ||
                    remaining.ContainsKey(plot.PlotId))
                    return new Result(Status.InvalidData, plot.PlotId);
                remaining.Add(plot.PlotId, plot.Kg);
            }

            string excess = null;
            foreach (var pickup in pickups)
            {
                if (string.IsNullOrWhiteSpace(pickup.PlotId) || pickup.Kg <= 0 ||
                    !remaining.TryGetValue(pickup.PlotId, out long available))
                    return new Result(Status.InvalidData, pickup.PlotId);

                // Compare before subtraction so even repeated long.MaxValue loads cannot overflow.
                if (pickup.Kg > available)
                {
                    if (excess == null || string.CompareOrdinal(pickup.PlotId, excess) < 0)
                        excess = pickup.PlotId;
                }
                else remaining[pickup.PlotId] = available - pickup.Kg;
            }
            if (excess != null) return new Result(Status.OverPickup, excess);

            var plots = new Balance[remaining.Count];
            int index = 0;
            var state = Status.NoFullPallet;
            foreach (var plot in remaining)
            {
                var balance = new Balance(plot.Key, plot.Value, capacityKg);
                plots[index++] = balance;
                if (balance.Ready) state = Status.Ready;
            }
            return new Result(state, plots: plots);
        }
    }
}
