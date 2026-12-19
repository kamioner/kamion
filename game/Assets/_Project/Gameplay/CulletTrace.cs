using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CulletTrace
    {
        public enum Kind { Deposit, Withdrawal }
        public enum Outcome { Filled, InsufficientStock }

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly Kind Type;
            public readonly long Minute;
            public readonly long Grams;

            public Entry(string id, Kind type, long minute, long grams)
            {
                Id = id;
                Type = type;
                Minute = minute;
                Grams = grams;
            }
        }

        public sealed class Trip
        {
            public string Id { get; }
            public Outcome Status { get; }
            public IReadOnlyList<(string BatchId, long Grams)> Sources { get; }
            public long BalanceGrams { get; }

            internal Trip(string id, Outcome status,
                IReadOnlyList<(string, long)> sources, long balance)
            {
                Id = id;
                Status = status;
                Sources = sources;
                BalanceGrams = balance;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Trip> Trips { get; }
            public long BalanceGrams { get; }

            internal Report(List<Trip> trips, long balance)
            {
                Trips = trips.AsReadOnly();
                BalanceGrams = balance;
            }
        }

        // One declaration for all trips. Invalid logs throw ArgumentException,
        // unrepresentable stock throws OverflowException. Shortages are trip outcomes.
        public static (CargoFit.Verdict Status, Report Result) Replay(
            CargoFit.Feature? declared, IReadOnlyList<Entry> entries)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            var ordered = new List<Entry>(entries.Count);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long previous = 0;
            foreach (var e in entries)
            {
                if (string.IsNullOrWhiteSpace(e.Id) || e.Id.Trim() != e.Id || !ids.Add(e.Id))
                    throw new ArgumentException("Expected a unique, trimmed event ID.", nameof(entries));
                if (e.Type != Kind.Deposit && e.Type != Kind.Withdrawal)
                    throw new ArgumentOutOfRangeException(nameof(entries), "Unknown event type.");
                if (e.Minute < previous || e.Grams <= 0)
                    throw new ArgumentOutOfRangeException(nameof(entries),
                        "Expected nondecreasing nonnegative minutes and positive grams.");
                ordered.Add(e);
                previous = e.Minute;
            }

            // Only reorder simultaneous events, including ties across event types.
            for (int start = 0; start < ordered.Count;)
            {
                int end = start + 1;
                while (end < ordered.Count && ordered[end].Minute == ordered[start].Minute) end++;
                if (end - start > 1)
                    ordered.Sort(start, end - start, ById);
                start = end;
            }

            var trips = new List<Trip>();
            var batches = new Queue<Entry>();
            long balance = 0;
            long headRemaining = 0;
            foreach (var e in ordered)
            {
                if (e.Type == Kind.Deposit)
                {
                    balance = checked(balance + e.Grams);
                    batches.Enqueue(e);
                    continue;
                }

                if (e.Grams > balance)
                {
                    trips.Add(new Trip(e.Id, Outcome.InsufficientStock,
                        Array.Empty<(string, long)>(), balance));
                    continue;
                }

                var sources = new List<(string, long)>();
                long needed = e.Grams;
                while (needed > 0)
                {
                    var batch = batches.Peek();
                    if (headRemaining == 0) headRemaining = batch.Grams;
                    long taken = Math.Min(needed, headRemaining);
                    sources.Add((batch.Id, taken));
                    needed -= taken;
                    headRemaining -= taken;
                    if (headRemaining == 0) batches.Dequeue();
                }
                balance -= e.Grams;
                trips.Add(new Trip(e.Id, Outcome.Filled, sources.AsReadOnly(), balance));
            }
            return (verdict, new Report(trips, balance));
        }

        private static readonly IComparer<Entry> ById =
            Comparer<Entry>.Create((a, b) => string.CompareOrdinal(a.Id, b.Id));
    }
}
