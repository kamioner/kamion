using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardSplitReceipt
    {
        public sealed class Trip
        {
            public string ClientId, Id;
            public long DueGrosze;
            public IReadOnlyList<string> Plots;
        }

        // A signature has a plot and zero amount. A payment has no plot.
        public readonly struct Entry
        {
            public readonly string Id, TripId, PlotId;
            public readonly long Minute, Grosze;

            public Entry(string id, string tripId, long minute, string plotId = null, long grosze = 0)
            {
                Id = id;
                TripId = tripId;
                Minute = minute;
                PlotId = plotId;
                Grosze = grosze;
            }
        }

        private sealed class Balance
        {
            public long Remaining;
            public readonly HashSet<string> Unsigned = new HashSet<string>(StringComparer.Ordinal);
        }

        public sealed class Result
        {
            public IReadOnlyList<(string TripId, long Minute)> Completed { get; }
            public long? OffersMinute { get; }

            internal Result(List<(string TripId, long Minute)> completed)
            {
                Completed = completed.AsReadOnly();
                if (completed.Count >= 3) OffersMinute = completed[2].Minute; // D102
            }
        }

        // Invalid history throws. Pending trips are valid and absent from Completed.
        public static (CargoFit.Verdict Status, Result Receipt) Evaluate(
            CargoFit.Feature? declared, string clientId, IReadOnlyList<Trip> trips,
            IReadOnlyList<Entry> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);

            if (string.IsNullOrWhiteSpace(clientId) || trips == null || history == null)
                throw new ArgumentException("Missing client, trips or history.");

            var balances = new Dictionary<string, Balance>(StringComparer.Ordinal);
            foreach (var trip in trips)
            {
                if (trip == null || trip.ClientId != clientId || string.IsNullOrWhiteSpace(trip.Id)
                    || trip.DueGrosze <= 0 || trip.Plots == null || trip.Plots.Count == 0)
                    throw new ArgumentException("Invalid trip.", nameof(trips));

                var balance = new Balance { Remaining = trip.DueGrosze };
                balances.Add(trip.Id, balance);
                foreach (var plot in trip.Plots)
                    if (string.IsNullOrWhiteSpace(plot) || !balance.Unsigned.Add(plot))
                        throw new ArgumentException("Invalid or duplicate plot.", nameof(trips));
            }

            var seen = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var completed = new List<(string TripId, long Minute)>();
            long previous = 0;
            foreach (var e in history)
            {
                if (string.IsNullOrWhiteSpace(e.Id) || string.IsNullOrWhiteSpace(e.TripId)
                    || !balances.TryGetValue(e.TripId, out var balance))
                    throw new ArgumentException("Invalid event or unknown trip.", nameof(history));

                if (seen.TryGetValue(e.Id, out var original))
                {
                    if (!original.Equals(e))
                        throw new ArgumentException("Conflicting event ID.", nameof(history));
                    continue;
                }
                seen.Add(e.Id, e);
                if (e.Minute < previous)
                    throw new ArgumentException("Invalid simulation time.", nameof(history));
                previous = e.Minute;

                if (e.PlotId == null)
                {
                    // Bound before subtraction, even for long.MaxValue amounts.
                    if (e.Grosze <= 0 || e.Grosze > balance.Remaining)
                        throw new ArgumentException("Invalid payment.", nameof(history));
                    balance.Remaining -= e.Grosze;
                }
                else if (e.Grosze != 0 || !balance.Unsigned.Remove(e.PlotId))
                    throw new ArgumentException("Invalid or repeated signature.", nameof(history));

                if (balance.Remaining == 0 && balance.Unsigned.Count == 0)
                    completed.Add((e.TripId, e.Minute));
            }

            completed.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute) : string.CompareOrdinal(a.TripId, b.TripId));
            return (fit.Status, new Result(completed));
        }
    }
}
