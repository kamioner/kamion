using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCrateDeposit
    {
        // Current snapshot: one deposit per crate number, including closed entries.
        public readonly struct Deposit
        {
            public readonly string Number;
            public readonly string CustomerId;
            public readonly long OriginalGrosze;
            public readonly bool IsOpen;

            public Deposit(string number, string customerId, long originalGrosze, bool isOpen)
            {
                Number = number;
                CustomerId = customerId;
                OriginalGrosze = originalGrosze;
                IsOpen = isOpen;
            }
        }

        public enum Skip { Rescan, UnknownNumber, OtherCustomer, Closed }

        public sealed class Proposal
        {
            public long TotalGrosze { get; }
            public IReadOnlyList<Deposit> Refunds { get; }
            public IReadOnlyList<(string Number, Skip Reason)> Skipped { get; }

            internal Proposal(long total, List<Deposit> refunds, List<(string, Skip)> skipped)
            {
                TotalGrosze = total;
                Refunds = refunds.AsReadOnly();
                Skipped = skipped.AsReadOnly();
            }
        }

        // Invalid data throws ArgumentException, unrepresentable totals throw OverflowException.
        // A compatible trip with no eligible scans still reports all skip reasons.
        public static (CargoFit.Verdict Status, Proposal Result) Propose(
            CargoFit.Feature? declared, string customerId,
            IReadOnlyList<Deposit> deposits, IReadOnlyList<string> acceptedNumbers)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            ValidateId(customerId, nameof(customerId));
            if (deposits == null) throw new ArgumentNullException(nameof(deposits));
            if (acceptedNumbers == null) throw new ArgumentNullException(nameof(acceptedNumbers));

            var byNumber = new Dictionary<string, Deposit>(StringComparer.Ordinal);
            foreach (var deposit in deposits)
            {
                ValidateId(deposit.Number, nameof(deposits));
                ValidateId(deposit.CustomerId, nameof(deposits));
                if (deposit.OriginalGrosze <= 0)
                    throw new ArgumentOutOfRangeException(nameof(deposits), "Deposit must be positive.");
                if (!byNumber.TryAdd(deposit.Number, deposit))
                    throw new ArgumentException("Duplicate crate number.", nameof(deposits));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var refunds = new List<Deposit>();
            var skipped = new List<(string, Skip)>();
            long total = 0;
            foreach (string number in acceptedNumbers)
            {
                ValidateId(number, nameof(acceptedNumbers));
                if (!seen.Add(number)) skipped.Add((number, Skip.Rescan));
                else if (!byNumber.TryGetValue(number, out var deposit)) skipped.Add((number, Skip.UnknownNumber));
                else if (deposit.CustomerId != customerId) skipped.Add((number, Skip.OtherCustomer));
                else if (!deposit.IsOpen) skipped.Add((number, Skip.Closed));
                else
                {
                    total = checked(total + deposit.OriginalGrosze);
                    refunds.Add(deposit);
                }
            }
            return (verdict, new Proposal(total, refunds, skipped));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a nonblank ID without surrounding whitespace.", parameter);
        }
    }
}
