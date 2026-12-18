using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateAging
    {
        public readonly struct Loan
        {
            public readonly string CrateId, CustomerId;
            public readonly long Issued, Due;
            public readonly long? Returned;

            public Loan(string crateId, string customerId, long issued, long due, long? returned = null)
            {
                CrateId = crateId;
                CustomerId = customerId;
                Issued = issued;
                Due = due;
                Returned = returned;
            }
        }

        public sealed class Customer
        {
            public string CustomerId { get; }
            public IReadOnlyList<Loan> Open { get; }
            public int OverdueCount { get; }
            public long LongestDelayMinutes { get; }

            internal Customer(string id, List<Loan> open, long minute)
            {
                CustomerId = id;
                Open = open.AsReadOnly();
                foreach (var loan in open)
                {
                    if (minute <= loan.Due) continue;
                    OverdueCount++;
                    LongestDelayMinutes = Math.Max(LongestDelayMinutes, checked(minute - loan.Due));
                }
            }
        }

        // One loan per crate and issue minute. Validate the entire history, including future issues.
        public static (CargoFit.Verdict Status, IReadOnlyList<Customer> Customers) At(
            CargoFit.Feature? declared, long minute, IReadOnlyList<Loan> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (minute < 0) throw new ArgumentOutOfRangeException(nameof(minute));
            if (history == null) throw new ArgumentNullException(nameof(history));

            var ordered = new List<Loan>(history);
            foreach (var loan in ordered)
            {
                if (string.IsNullOrWhiteSpace(loan.CrateId) || string.IsNullOrWhiteSpace(loan.CustomerId))
                    throw new ArgumentException("Missing crate or customer ID.", nameof(history));
                if (loan.Issued < 0 || loan.Due <= loan.Issued || loan.Returned <= loan.Issued)
                    throw new ArgumentOutOfRangeException(nameof(history), "Invalid loan interval.");
            }
            ordered.Sort((a, b) =>
            {
                int byId = string.CompareOrdinal(a.CrateId, b.CrateId);
                return byId != 0 ? byId : a.Issued.CompareTo(b.Issued);
            });

            var groups = new SortedDictionary<string, List<Loan>>(StringComparer.Ordinal);
            Loan previous = default;
            foreach (var loan in ordered)
            {
                if (previous.CrateId == loan.CrateId &&
                    (!previous.Returned.HasValue || previous.Returned.Value > loan.Issued))
                    throw new ArgumentException("Duplicate or overlapping crate loans.", nameof(history));
                previous = loan;

                // Open on [Issued, Returned). A future return has no effect on current delay.
                if (minute < loan.Issued || minute >= loan.Returned) continue;
                if (!groups.TryGetValue(loan.CustomerId, out var open))
                    groups.Add(loan.CustomerId, open = new List<Loan>());
                open.Add(loan);
            }

            var customers = new List<Customer>(groups.Count);
            foreach (var group in groups)
                customers.Add(new Customer(group.Key, group.Value, minute));
            return (fit.Status, customers.AsReadOnly());
        }
    }
}
