using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LoomDeposit
    {
        public enum ActionKind { Issue, Return }
        public enum Status { Blocked, InvalidData, Infeasible, Success }

        public readonly struct Rate
        {
            public readonly long FromMinute, UntilMinute, Grosze;

            public Rate(long fromMinute, long untilMinute, long grosze)
            {
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                Grosze = grosze;
            }
        }

        public readonly struct Movement
        {
            public readonly long Minute;
            public readonly ActionKind Kind;
            public readonly string RackId, WorkshopId;

            public Movement(long minute, ActionKind kind, string rackId, string workshopId)
            {
                Minute = minute;
                Kind = kind;
                RackId = rackId;
                WorkshopId = workshopId;
            }
        }

        public sealed class Report
        {
            public IReadOnlyDictionary<string, (string WorkshopId, long Grosze)> OpenByRack { get; }
            public IReadOnlyDictionary<string, (long Released, long Remaining)> GroszeByWorkshop { get; }

            internal Report(SortedDictionary<string, (string, long)> open,
                SortedDictionary<string, (long, long)> totals)
            {
                OpenByRack = open;
                GroszeByWorkshop = totals;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Rates are global, positive and valid in [from, until). Only issues need coverage.
        // Movements use absolute simulation minutes, with input order breaking time ties.
        public static (CargoFit.Verdict Fit, Status State, Report Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Rate> rates, IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);
            if (rates == null || movements == null)
                return (fit, Status.InvalidData, null);

            var prices = new List<Rate>(rates);
            prices.Sort((a, b) => a.FromMinute.CompareTo(b.FromMinute));
            long previousEnd = 0;
            foreach (var price in prices)
            {
                if (price.FromMinute < previousEnd || price.UntilMinute <= price.FromMinute ||
                    price.Grosze <= 0)
                    return (fit, Status.InvalidData, null);
                previousEnd = price.UntilMinute;
            }

            long previousMinute = 0;
            foreach (var move in movements)
            {
                if (move.Minute < previousMinute || !ValidId(move.RackId) || !ValidId(move.WorkshopId) ||
                    (move.Kind != ActionKind.Issue && move.Kind != ActionKind.Return))
                    return (fit, Status.InvalidData, null);
                previousMinute = move.Minute;
            }

            var open = new SortedDictionary<string, (string WorkshopId, long Grosze)>(StringComparer.Ordinal);
            var totals = new SortedDictionary<string, (long Released, long Remaining)>(StringComparer.Ordinal);
            int index = 0;
            foreach (var move in movements)
            {
                totals.TryGetValue(move.WorkshopId, out var sum);
                if (move.Kind == ActionKind.Issue)
                {
                    while (index < prices.Count && prices[index].UntilMinute <= move.Minute)
                        index++;
                    if (index == prices.Count || move.Minute < prices[index].FromMinute ||
                        open.ContainsKey(move.RackId))
                        return (fit, Status.Infeasible, null);

                    long amount = prices[index].Grosze;
                    if (sum.Remaining > long.MaxValue - amount)
                        return (fit, Status.InvalidData, null);
                    sum.Remaining += amount;
                    open.Add(move.RackId, (move.WorkshopId, amount));
                }
                else
                {
                    if (!open.TryGetValue(move.RackId, out var issue) || issue.WorkshopId != move.WorkshopId)
                        return (fit, Status.Infeasible, null);
                    if (sum.Released > long.MaxValue - issue.Grosze)
                        return (fit, Status.InvalidData, null);
                    sum.Released += issue.Grosze;
                    sum.Remaining -= issue.Grosze;
                    open.Remove(move.RackId);
                }
                totals[move.WorkshopId] = sum;
            }
            return (fit, Status.Success, new Report(open, totals));
        }
    }
}
