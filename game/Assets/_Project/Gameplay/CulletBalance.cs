using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletBalance
    {
        public enum Kind { Receipt, Rejection, Dispatch }
        public enum Outcome { Blocked, InvalidData, Infeasible, Completed }

        public readonly struct Stock
        {
            public readonly string ColorId;
            public readonly long OpeningG, MeasuredG;

            public Stock(string colorId, long openingG, long measuredG)
            {
                ColorId = colorId;
                OpeningG = openingG;
                MeasuredG = measuredG;
            }
        }

        public readonly struct Movement
        {
            public readonly string Id, ColorId;
            public readonly long Minute, MassG;
            public readonly Kind Type;

            public Movement(string id, string colorId, long minute, Kind type, long massG)
            {
                Id = id;
                ColorId = colorId;
                Minute = minute;
                Type = type;
                MassG = massG;
            }
        }

        public sealed class Line
        {
            public Stock Stock { get; }
            public long ReceivedG { get; private set; }
            public long RejectedG { get; private set; }
            public long DispatchedG { get; private set; }
            public long ExpectedG { get; private set; }
            public long DifferenceG => Stock.MeasuredG - ExpectedG;

            internal Line(Stock stock)
            {
                Stock = stock;
                ExpectedG = stock.OpeningG;
            }

            internal bool Apply(Movement move)
            {
                checked
                {
                    if (move.Type == Kind.Receipt)
                    {
                        ExpectedG += move.MassG;
                        ReceivedG += move.MassG;
                    }
                    else
                    {
                        if (move.MassG > ExpectedG) return false;
                        ExpectedG -= move.MassG;
                        if (move.Type == Kind.Rejection) RejectedG += move.MassG;
                        else DispatchedG += move.MassG;
                    }
                }
                return true;
            }
        }

        // Day zero starts at minute zero. Opening precedes movements at midnight.
        // Validate the entire ledger, but apply only movements in [start, end).
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Line> Lines) Reconcile(
            CargoFit.Feature? declared, long day, IReadOnlyList<Stock> stocks,
            IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Outcome.Blocked, null);

            const int minutesPerDay = 24 * 60;
            if (day < 0 || day >= long.MaxValue / minutesPerDay ||
                stocks == null || stocks.Count == 0 || movements == null)
                return (fit, Outcome.InvalidData, null);

            long start = day * minutesPerDay;
            long end = start + minutesPerDay;
            var colors = new SortedDictionary<string, Line>(StringComparer.Ordinal);
            foreach (var stock in stocks)
            {
                if (!ValidId(stock.ColorId) || stock.OpeningG < 0 || stock.MeasuredG < 0 ||
                    colors.ContainsKey(stock.ColorId))
                    return (fit, Outcome.InvalidData, null);
                colors.Add(stock.ColorId, new Line(stock));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var today = new List<Movement>();
            foreach (var move in movements)
            {
                if (!ValidId(move.Id) || !ids.Add(move.Id) || !ValidId(move.ColorId) ||
                    !colors.ContainsKey(move.ColorId) || move.Minute < 0 || move.MassG <= 0 ||
                    (move.Type != Kind.Receipt && move.Type != Kind.Rejection && move.Type != Kind.Dispatch))
                    return (fit, Outcome.InvalidData, null);
                if (move.Minute >= start && move.Minute < end) today.Add(move);
            }

            today.Sort((a, b) => a.Minute == b.Minute
                ? string.CompareOrdinal(a.Id, b.Id) : a.Minute.CompareTo(b.Minute));
            try
            {
                foreach (var move in today)
                    if (!colors[move.ColorId].Apply(move))
                        return (fit, Outcome.Infeasible, null);
            }
            catch (OverflowException)
            {
                return (fit, Outcome.InvalidData, null);
            }
            return (fit, Outcome.Completed, new List<Line>(colors.Values).AsReadOnly());
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
