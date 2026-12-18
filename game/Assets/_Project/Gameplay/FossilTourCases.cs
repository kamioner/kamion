using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class FossilTourCases
    {
        public enum Action { Issue, Return }
        public enum Outcome { Blocked, InvalidData, Sufficient, NeedsStock }

        public readonly struct Movement
        {
            public readonly string TypeId;
            public readonly long Minute;
            public readonly Action Kind;
            public readonly long Quantity;

            public Movement(string typeId, long minute, Action kind, long quantity)
            {
                TypeId = typeId;
                Minute = minute;
                Kind = kind;
                Quantity = quantity;
            }
        }

        public readonly struct Requirement
        {
            public readonly string TypeId;
            public readonly long Additional;
            public readonly long? FirstPeakMinute;

            internal Requirement(string typeId, long additional, long? firstPeakMinute)
            {
                TypeId = typeId;
                Additional = additional;
                FirstPeakMinute = firstPeakMinute;
            }
        }

        private sealed class Stock
        {
            public long Balance;
            public long Additional;
            public long? FirstPeakMinute;
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Requirement> Requirements)
            Calculate(CargoFit.Feature? declared, IReadOnlyList<(string TypeId, long Initial)> types,
                IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);
            if (types == null || types.Count == 0 || movements == null)
                return (fit, Outcome.InvalidData, null);

            var stocks = new SortedDictionary<string, Stock>(StringComparer.Ordinal);
            foreach (var type in types)
            {
                if (string.IsNullOrWhiteSpace(type.TypeId) || type.Initial < 0 ||
                    stocks.ContainsKey(type.TypeId))
                    return (fit, Outcome.InvalidData, null);
                stocks.Add(type.TypeId, new Stock { Balance = type.Initial });
            }

            try
            {
                // Stable sort preserves input order for movements in the same minute.
                foreach (var move in movements.OrderBy(m => m.Minute))
                {
                    if (move.Minute < 0 || move.Quantity <= 0 ||
                        (move.Kind != Action.Issue && move.Kind != Action.Return) ||
                        string.IsNullOrWhiteSpace(move.TypeId) ||
                        !stocks.TryGetValue(move.TypeId, out var stock))
                        return (fit, Outcome.InvalidData, null);

                    // Keep the signed balance so later returns repay earlier shortages.
                    long delta = move.Kind == Action.Return ? move.Quantity : -move.Quantity;
                    stock.Balance = checked(stock.Balance + delta);
                    if (stock.Balance < -stock.Additional)
                    {
                        stock.Additional = checked(-stock.Balance);
                        stock.FirstPeakMinute = move.Minute;
                    }
                }
            }
            catch (OverflowException)
            {
                return (fit, Outcome.InvalidData, null);
            }

            var results = new List<Requirement>(stocks.Count);
            var outcome = Outcome.Sufficient;
            foreach (var pair in stocks)
            {
                var stock = pair.Value;
                if (stock.Additional > 0) outcome = Outcome.NeedsStock;
                results.Add(new Requirement(pair.Key, stock.Additional, stock.FirstPeakMinute));
            }
            return (fit, outcome, results.AsReadOnly());
        }
    }
}
