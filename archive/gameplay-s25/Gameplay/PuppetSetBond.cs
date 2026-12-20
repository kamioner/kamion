using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // One row per outstanding palletized item. Amounts are PLN grosz.
    public static class PuppetSetBond
    {
        public enum Kind { Screen, Crate }
        public enum Status { Success, CargoBlocked, InvalidData, LimitExceeded }

        public struct Model
        {
            public string Id;
            public Kind Type;
            public long DailyGr;
        }

        public struct Rental
        {
            public string Id, TeamId, ModelId;
            public long FromMinute, DueMinute;
        }

        public sealed class Report
        {
            public readonly List<(string RentalId, long Days, long BondGr, bool Overdue)> Items = new();
            public readonly SortedDictionary<string, long> TeamGr = new(StringComparer.Ordinal);
            public readonly SortedDictionary<string, long> TheatreGr = new(StringComparer.Ordinal);
        }

        static bool Valid(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (Status State, CargoFit.Verdict Fit, Report Result) Calculate(
            CargoFit.Feature? declared, long nowMinute,
            IReadOnlyList<(string Id, long LimitGr)> theatres,
            IReadOnlyList<(string Id, string TheatreId)> teams,
            IReadOnlyList<Model> models, IReadOnlyList<Rental> rentals)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (Status.CargoBlocked, fit, null);

            var invalid = (Status.InvalidData, fit, (Report)null);
            if (nowMinute < 0 || theatres == null || teams == null || models == null || rentals == null)
                return invalid;

            var report = new Report();
            var limits = new Dictionary<string, long>(StringComparer.Ordinal);
            var owners = new Dictionary<string, string>(StringComparer.Ordinal);
            var rates = new Dictionary<string, long>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var theatre in theatres)
            {
                if (!Valid(theatre.Id) || theatre.LimitGr < 0 || !limits.TryAdd(theatre.Id, theatre.LimitGr))
                    return invalid;
                report.TheatreGr.Add(theatre.Id, 0);
            }
            foreach (var team in teams)
            {
                if (!Valid(team.Id) || !Valid(team.TheatreId) || !limits.ContainsKey(team.TheatreId)
                    || !owners.TryAdd(team.Id, team.TheatreId))
                    return invalid;
                report.TeamGr.Add(team.Id, 0);
            }
            foreach (var model in models)
            {
                if (!Valid(model.Id) || (model.Type != Kind.Screen && model.Type != Kind.Crate)
                    || model.DailyGr < 0 || !rates.TryAdd(model.Id, model.DailyGr))
                    return invalid;
            }

            try
            {
                foreach (var item in rentals)
                {
                    if (!Valid(item.Id) || !seen.Add(item.Id) || !Valid(item.TeamId)
                        || !owners.TryGetValue(item.TeamId, out var theatre)
                        || !Valid(item.ModelId) || !rates.TryGetValue(item.ModelId, out var rate)
                        || item.FromMinute < 0 || item.FromMinute > nowMinute || item.DueMinute <= item.FromMinute)
                        return invalid;

                    // Started 24-hour periods in the agreed [from, due) interval.
                    long days = 1 + (item.DueMinute - item.FromMinute - 1) / (24 * 60);
                    checked
                    {
                        long amount = rate * days;
                        report.TeamGr[item.TeamId] += amount;
                        report.TheatreGr[theatre] += amount;
                        report.Items.Add((item.Id, days, amount, nowMinute >= item.DueMinute));
                    }
                }
            }
            catch (OverflowException)
            {
                return invalid;
            }

            foreach (var total in report.TheatreGr)
                if (total.Value > limits[total.Key])
                    return (Status.LimitExceeded, fit, null);
            return (Status.Success, fit, report);
        }
    }
}
