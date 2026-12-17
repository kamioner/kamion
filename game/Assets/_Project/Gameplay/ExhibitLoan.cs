using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ExhibitLoan
    {
        public enum Outcome { Skipped, InvalidInput, NoOverdue, Success }

        public readonly struct Extension
        {
            public readonly long DueMinute;
            public readonly bool Approved;

            public Extension(long dueMinute, bool approved)
            {
                DueMinute = dueMinute;
                Approved = approved;
            }
        }

        public readonly struct Loan
        {
            public readonly string Id;
            public readonly long ContractDueMinute;
            public readonly long? ReturnedMinute;
            public readonly IReadOnlyList<Extension> Extensions;

            public Loan(string id, long contractDueMinute, long? returnedMinute, params Extension[] extensions)
            {
                Id = id;
                ContractDueMinute = contractDueMinute;
                ReturnedMinute = returnedMinute;
                Extensions = extensions;
            }
        }

        // All minutes use the same simulation epoch. Only open loans use evaluatedMinute.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<(string Id, long Minutes)> Overdue)
            Evaluate(CargoFit.Feature? declared, IReadOnlyList<Loan> loans, long evaluatedMinute)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<(string, long)>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Skipped, empty);
            if (loans == null || evaluatedMinute < 0)
                return (fit, Outcome.InvalidInput, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var overdue = new List<(string Id, long Minutes)>();
            foreach (var loan in loans)
            {
                if (string.IsNullOrWhiteSpace(loan.Id) || !ids.Add(loan.Id) ||
                    loan.ContractDueMinute < 0 || loan.ReturnedMinute < 0 || loan.Extensions == null)
                    return (fit, Outcome.InvalidInput, empty);

                long due = loan.ContractDueMinute;
                foreach (var extension in loan.Extensions)
                {
                    if (extension.DueMinute < 0) return (fit, Outcome.InvalidInput, empty);
                    if (extension.Approved) due = Math.Max(due, extension.DueMinute);
                }

                long end = loan.ReturnedMinute ?? evaluatedMinute;
                if (end > due) overdue.Add((loan.Id, checked(end - due)));
            }

            if (overdue.Count == 0) return (fit, Outcome.NoOverdue, empty);
            overdue.Sort((a, b) => a.Minutes != b.Minutes
                ? b.Minutes.CompareTo(a.Minutes)
                : string.CompareOrdinal(a.Id, b.Id));
            return (fit, Outcome.Success, overdue);
        }
    }
}
