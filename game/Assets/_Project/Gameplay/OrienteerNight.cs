using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerNight
    {
        public readonly struct Trip
        {
            public readonly string Id;
            public readonly string ClientId;
            public readonly long? PaidMinute;
            public readonly long AmountGrosze;
            public readonly bool Successful;

            // Null payment time means unpaid, even if a price was agreed.
            public Trip(string id, string clientId, long? paidMinute, long amountGrosze, bool successful)
            {
                Id = id;
                ClientId = clientId;
                PaidMinute = paidMinute;
                AmountGrosze = amountGrosze;
                Successful = successful;
            }
        }

        public enum Outcome { Blocked, InvalidData, Ready }

        public sealed class Report
        {
            public IReadOnlyList<string> TripIds { get; }
            public long RevenueGrosze { get; }
            public IReadOnlyList<string> NewRegularClientIds { get; }

            internal Report(List<string> trips, long revenue, List<string> clients)
            {
                TripIds = trips.AsReadOnly();
                RevenueGrosze = revenue;
                NewRegularClientIds = clients.AsReadOnly();
            }
        }

        // Complete history of one company. Days start at zero. Equal payment times
        // retain input event order. D102 settings supply a threshold of three.
        public static (CargoFit.Verdict Fit, Outcome Status, Report Value) Summarize(
            CargoFit.Feature? declared, long day, int threshold, IReadOnlyList<Trip> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            const int minutesPerDay = 24 * 60;
            if (day < 0 || day > long.MaxValue / minutesPerDay || threshold <= 0 || history == null)
                return (fit, Outcome.InvalidData, null);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var successes = new Dictionary<string, int>(StringComparer.Ordinal);
            var today = new List<int>();
            long revenue = 0;
            for (int i = 0; i < history.Count; i++)
            {
                var trip = history[i];
                if (string.IsNullOrWhiteSpace(trip.Id) || string.IsNullOrWhiteSpace(trip.ClientId) ||
                    !seen.Add(trip.Id) || trip.AmountGrosze < 0 || trip.PaidMinute < 0)
                    return (fit, Outcome.InvalidData, null);

                if (!trip.PaidMinute.HasValue) continue;
                long paidDay = trip.PaidMinute.Value / minutesPerDay;
                if (paidDay < day && trip.Successful)
                    Increment(successes, trip.ClientId);
                if (paidDay != day) continue;

                if (trip.AmountGrosze > long.MaxValue - revenue)
                    return (fit, Outcome.InvalidData, null);
                revenue += trip.AmountGrosze;
                today.Add(i);
            }

            today.Sort((a, b) =>
            {
                int order = Nullable.Compare(history[a].PaidMinute, history[b].PaidMinute);
                return order != 0 ? order : a.CompareTo(b);
            });

            var ids = new List<string>(today.Count);
            var clients = new List<string>();
            foreach (int index in today)
            {
                var trip = history[index];
                ids.Add(trip.Id);
                if (trip.Successful && Increment(successes, trip.ClientId) == threshold)
                    clients.Add(trip.ClientId);
            }
            return (fit, Outcome.Ready, new Report(ids, revenue, clients));
        }

        private static int Increment(Dictionary<string, int> counts, string client)
        {
            counts.TryGetValue(client, out int previous);
            return counts[client] = previous + 1;
        }
    }
}
