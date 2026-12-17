using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryTicket
    {
        public enum Stage { Issue, Receipt }
        public enum Status { InvalidInput, Unknown, Incompatible, NoMatch, Confirmed }

        public readonly struct Entry
        {
            public readonly string TripId;
            public readonly string Number;
            public readonly Stage Stage;
            public readonly long Kg;

            public Entry(string tripId, string number, Stage stage, long kg)
            {
                TripId = tripId;
                Number = number;
                Stage = stage;
                Kg = kg;
            }
        }

        private sealed class Ticket
        {
            public readonly long Kg;
            public bool Issued;
            public bool Received;
            public bool Conflict;

            public Ticket(long kg) => Kg = kg;
        }

        public static (Status Status, long ConfirmedKg, IReadOnlyList<string> Numbers) Check(
            CargoFit.Feature? declared, string tripId, IEnumerable<Entry> entries)
        {
            (Status, long, IReadOnlyList<string>) Empty(Status status) =>
                (status, 0L, Array.Empty<string>());

            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return Empty(Status.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return Empty(Status.Incompatible);
            if (string.IsNullOrWhiteSpace(tripId) || entries == null)
                return Empty(Status.InvalidInput);

            var tickets = new SortedDictionary<string, Ticket>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.TripId)) return Empty(Status.InvalidInput);
                if (entry.TripId != tripId) continue;
                if (string.IsNullOrWhiteSpace(entry.Number) || entry.Kg <= 0 ||
                    (entry.Stage != Stage.Issue && entry.Stage != Stage.Receipt))
                    return Empty(Status.InvalidInput);

                if (!tickets.TryGetValue(entry.Number, out var ticket))
                {
                    ticket = new Ticket(entry.Kg);
                    tickets.Add(entry.Number, ticket);
                }

                // A later duplicate cannot undo a conflict.
                ticket.Conflict |= ticket.Kg != entry.Kg;
                if (entry.Stage == Stage.Issue) ticket.Issued = true;
                else ticket.Received = true;
            }

            long total = 0;
            var numbers = new List<string>();
            foreach (var pair in tickets)
            {
                var ticket = pair.Value;
                if (ticket.Conflict || !ticket.Issued || !ticket.Received) continue;
                if (ticket.Kg > long.MaxValue - total) return Empty(Status.InvalidInput);
                total += ticket.Kg;
                numbers.Add(pair.Key);
            }

            if (numbers.Count == 0) return Empty(Status.NoMatch);
            return (Status.Confirmed, total, numbers.AsReadOnly());
        }
    }
}
