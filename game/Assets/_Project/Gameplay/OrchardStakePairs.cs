using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardStakePairs
    {
        public readonly struct Plot
        {
            public readonly string Id;
            public readonly long StakesPerTree, TiesPerTree;

            public Plot(string id, long stakesPerTree, long tiesPerTree)
            {
                Id = id;
                StakesPerTree = stakesPerTree;
                TiesPerTree = tiesPerTree;
            }
        }

        public readonly struct Stock
        {
            public readonly string PlotId;
            public readonly long Trees, Stakes, Ties;

            public Stock(string plotId, long trees, long stakes, long ties)
            {
                PlotId = plotId;
                Trees = trees;
                Stakes = stakes;
                Ties = ties;
            }
        }

        public readonly struct Balance
        {
            public readonly long Kits;
            public readonly Stock Remaining;

            internal Balance(Plot plot, Stock stock)
            {
                Kits = Math.Min(stock.Trees, Math.Min(stock.Stakes / plot.StakesPerTree,
                    stock.Ties / plot.TiesPerTree));
                // Division bounds each product by the available stock.
                Remaining = new Stock(plot.Id, stock.Trees - Kits,
                    checked(stock.Stakes - Kits * plot.StakesPerTree),
                    checked(stock.Ties - Kits * plot.TiesPerTree));
            }
        }

        // One snapshot per plot at most. Missing stock means zero. Output follows plot order.
        public static (CargoFit.Verdict Status, IReadOnlyList<Balance> Results) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Plot> plots, IReadOnlyList<Stock> stocks)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (plots == null) throw new ArgumentNullException(nameof(plots));
            if (stocks == null) throw new ArgumentNullException(nameof(stocks));

            var byId = new Dictionary<string, Stock>(StringComparer.Ordinal);
            foreach (var stock in stocks)
            {
                if (string.IsNullOrWhiteSpace(stock.PlotId) || stock.Trees < 0 ||
                    stock.Stakes < 0 || stock.Ties < 0 || byId.ContainsKey(stock.PlotId))
                    throw new ArgumentException("Invalid or duplicate stock.", nameof(stocks));
                byId.Add(stock.PlotId, stock);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var results = new List<Balance>(plots.Count);
            foreach (var plot in plots)
            {
                if (string.IsNullOrWhiteSpace(plot.Id) || !ids.Add(plot.Id) ||
                    plot.StakesPerTree <= 0 || plot.TiesPerTree <= 0)
                    throw new ArgumentException("Invalid or duplicate plot.", nameof(plots));

                byId.TryGetValue(plot.Id, out var stock);
                byId.Remove(plot.Id);
                results.Add(new Balance(plot, stock));
            }
            if (byId.Count != 0)
                throw new ArgumentException("Stock references an unknown plot.", nameof(stocks));

            return (fit.Status, results.AsReadOnly());
        }
    }
}
