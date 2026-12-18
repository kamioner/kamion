using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritReceiptMatch
    {
        public readonly struct Ticket
        {
            public readonly string TripId;
            public readonly long Kg;

            public Ticket(string tripId, long kg)
            {
                TripId = tripId;
                Kg = kg;
            }
        }

        public enum Reason { MissingIssue, MissingConfirmation, OutsideTolerance }

        public readonly struct Issue
        {
            public readonly string TripId;
            public readonly Reason Reason;
            public readonly long? DifferenceKg;

            internal Issue(string tripId, Reason reason, long? differenceKg = null)
            {
                TripId = tripId;
                Reason = reason;
                DifferenceKg = differenceKg;
            }
        }

        // Invalid compatible scenarios throw before any partial report can escape.
        // Only a Compatible verdict with no issues represents a clean reconciliation.
        public static (CargoFit.Verdict Status, IReadOnlyList<Issue> Issues) Match(
            CargoFit.Feature? declared, IReadOnlyList<Ticket> issued,
            IReadOnlyList<Ticket> confirmed, long toleranceKg)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Issue>());
            if (toleranceKg < 0) throw new ArgumentOutOfRangeException(nameof(toleranceKg));

            var releases = Index(issued, nameof(issued));
            var receipts = Index(confirmed, nameof(confirmed));
            var issues = new List<Issue>();
            foreach (var release in releases)
            {
                if (!receipts.TryGetValue(release.Key, out long received))
                {
                    issues.Add(new Issue(release.Key, Reason.MissingConfirmation));
                    continue;
                }

                // Both weights are nonnegative, so the difference cannot reach long.MinValue.
                long delta = checked(received - release.Value);
                if (Math.Abs(delta) > toleranceKg)
                    issues.Add(new Issue(release.Key, Reason.OutsideTolerance, delta));
            }

            foreach (var receipt in receipts)
                if (!releases.ContainsKey(receipt.Key))
                    issues.Add(new Issue(receipt.Key, Reason.MissingIssue));

            issues.Sort((a, b) => string.CompareOrdinal(a.TripId, b.TripId));
            return (fit.Status, issues.AsReadOnly());
        }

        private static Dictionary<string, long> Index(IReadOnlyList<Ticket> tickets, string parameter)
        {
            if (tickets == null) throw new ArgumentNullException(parameter);
            var index = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var ticket in tickets)
            {
                if (string.IsNullOrWhiteSpace(ticket.TripId))
                    throw new ArgumentException("Trip ID is required.", parameter);
                if (ticket.Kg < 0)
                    throw new ArgumentOutOfRangeException(parameter, "Negative weight.");
                if (!index.TryAdd(ticket.TripId, ticket.Kg))
                    throw new ArgumentException("Duplicate trip ID.", parameter);
            }
            return index;
        }
    }
}
