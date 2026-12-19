using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyHaulCrates
    {
        public enum Outcome
        {
            NotEvaluated,
            InvalidData,
            Overflow,
            OverReturn,
            Balanced
        }

        public enum MovementKind
        {
            Issue,
            Return
        }

        public readonly struct OpeningBalance
        {
            public readonly string RecipientId;
            public readonly string CrateTypeId;
            public readonly long Count;

            public OpeningBalance(string recipientId, string crateTypeId, long count)
            {
                RecipientId = recipientId;
                CrateTypeId = crateTypeId;
                Count = count;
            }
        }

        public readonly struct Movement
        {
            public readonly string Id;
            public readonly MovementKind Kind;
            public readonly string RecipientId;
            public readonly string CrateTypeId;
            public readonly long Count;

            public Movement(string id, MovementKind kind, string recipientId, string crateTypeId, long count)
            {
                Id = id;
                Kind = kind;
                RecipientId = recipientId;
                CrateTypeId = crateTypeId;
                Count = count;
            }
        }

        public readonly struct Balance
        {
            public readonly string RecipientId;
            public readonly string CrateTypeId;
            public readonly long Count;

            internal Balance(string recipientId, string crateTypeId, long count)
            {
                RecipientId = recipientId;
                CrateTypeId = crateTypeId;
                Count = count;
            }
        }

        public readonly struct AppliedMovement
        {
            public readonly string Id;
            public readonly MovementKind Kind;
            public readonly string RecipientId;
            public readonly string CrateTypeId;
            public readonly long Count;
            public readonly long BalanceAfter;

            internal AppliedMovement(
                string id, MovementKind kind, string recipientId, string crateTypeId, long count, long balanceAfter)
            {
                Id = id;
                Kind = kind;
                RecipientId = recipientId;
                CrateTypeId = crateTypeId;
                Count = count;
                BalanceAfter = balanceAfter;
            }
        }

        public sealed class Violation
        {
            public int EventIndex { get; }
            public string EventId { get; }
            public string RecipientId { get; }
            public string CrateTypeId { get; }
            public long Available { get; }
            public long Requested { get; }
            public long Shortage { get; }

            internal Violation(
                int eventIndex, string eventId, string recipientId, string crateTypeId,
                long available, long requested, long shortage)
            {
                EventIndex = eventIndex;
                EventId = eventId;
                RecipientId = recipientId;
                CrateTypeId = crateTypeId;
                Available = available;
                Requested = requested;
                Shortage = shortage;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<Balance> Balances { get; }
            public IReadOnlyList<AppliedMovement> Applied { get; }
            public Violation FirstViolation { get; }
            public long TotalOpening { get; }
            public long TotalIssued { get; }
            public long TotalReturned { get; }
            public long TotalRemaining { get; }

            internal Result(
                IReadOnlyList<Balance> balances,
                IReadOnlyList<AppliedMovement> applied,
                Violation firstViolation,
                long totalOpening,
                long totalIssued,
                long totalReturned,
                long totalRemaining)
            {
                Balances = balances;
                Applied = applied;
                FirstViolation = firstViolation;
                TotalOpening = totalOpening;
                TotalIssued = totalIssued;
                TotalReturned = totalReturned;
                TotalRemaining = totalRemaining;
            }
        }

        private sealed class KeyComparer : IComparer<(string RecipientId, string CrateTypeId)>
        {
            public static readonly KeyComparer Instance = new KeyComparer();

            public int Compare((string RecipientId, string CrateTypeId) a, (string RecipientId, string CrateTypeId) b)
            {
                int recipient = StringComparer.Ordinal.Compare(a.RecipientId, b.RecipientId);
                return recipient != 0 ? recipient : StringComparer.Ordinal.Compare(a.CrateTypeId, b.CrateTypeId);
            }
        }

        // CargoFit requires Pallets | Refrigeration before any data evaluation.
        // Unknown or Incompatible returns the verdict with no result.
        // Balances are tracked per (RecipientId, CrateTypeId) with Ordinal comparison;
        // surplus at another recipient or crate type never covers a return.
        public static (CargoFit.Verdict Verdict, Outcome Status, Result Output) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<string> recipients,
            IReadOnlyList<string> crateTypes,
            IReadOnlyList<OpeningBalance> opening,
            IReadOnlyList<Movement> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.NotEvaluated, null);

            if (recipients == null || crateTypes == null || opening == null || movements == null)
                return (fit.Status, Outcome.InvalidData, null);

            var validRecipients = new HashSet<string>(StringComparer.Ordinal);
            foreach (var recipientId in recipients)
            {
                if (!IsValidId(recipientId) || !validRecipients.Add(recipientId))
                    return (fit.Status, Outcome.InvalidData, null);
            }

            var validCrateTypes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var crateTypeId in crateTypes)
            {
                if (!IsValidId(crateTypeId) || !validCrateTypes.Add(crateTypeId))
                    return (fit.Status, Outcome.InvalidData, null);
            }

            // Validate all opening rows and movements before summing or stepping so InvalidData
            // takes precedence over Overflow and OverReturn regardless of event position.
            var balances = new SortedDictionary<(string RecipientId, string CrateTypeId), long>(KeyComparer.Instance);
            foreach (var row in opening)
            {
                if (!IsValidId(row.RecipientId) || !IsValidId(row.CrateTypeId) ||
                    !validRecipients.Contains(row.RecipientId) || !validCrateTypes.Contains(row.CrateTypeId) ||
                    row.Count < 0)
                    return (fit.Status, Outcome.InvalidData, null);

                var key = (row.RecipientId, row.CrateTypeId);
                if (balances.ContainsKey(key))
                    return (fit.Status, Outcome.InvalidData, null);

                balances.Add(key, row.Count);
            }

            var movementIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var movement in movements)
            {
                if (!IsValidId(movement.Id) || !movementIds.Add(movement.Id) ||
                    (movement.Kind != MovementKind.Issue && movement.Kind != MovementKind.Return) ||
                    !IsValidId(movement.RecipientId) || !IsValidId(movement.CrateTypeId) ||
                    !validRecipients.Contains(movement.RecipientId) || !validCrateTypes.Contains(movement.CrateTypeId) ||
                    movement.Count <= 0)
                    return (fit.Status, Outcome.InvalidData, null);
            }

            var applied = new List<AppliedMovement>(movements.Count);
            long totalOpening = 0;
            long totalIssued = 0;
            long totalReturned = 0;

            try
            {
                foreach (var pair in balances)
                    totalOpening = checked(totalOpening + pair.Value);

                for (int i = 0; i < movements.Count; i++)
                {
                    var movement = movements[i];
                    var key = (movement.RecipientId, movement.CrateTypeId);
                    balances.TryGetValue(key, out long current);

                    if (movement.Kind == MovementKind.Issue)
                    {
                        long next = checked(current + movement.Count);
                        totalIssued = checked(totalIssued + movement.Count);
                        balances[key] = next;
                        applied.Add(new AppliedMovement(
                            movement.Id, movement.Kind, movement.RecipientId, movement.CrateTypeId,
                            movement.Count, next));
                    }
                    else
                    {
                        if (movement.Count > current)
                        {
                            // Requested > Available >= 0 guarantees Shortage fits in long without overflow.
                            var violation = new Violation(
                                i, movement.Id, movement.RecipientId, movement.CrateTypeId,
                                current, movement.Count, movement.Count - current);
                            var snapshot = BuildBalances(balances, out long remaining);
                            return (fit.Status, Outcome.OverReturn, new Result(
                                snapshot, applied.AsReadOnly(), violation,
                                totalOpening, totalIssued, totalReturned, remaining));
                        }

                        long next = current - movement.Count;
                        totalReturned = checked(totalReturned + movement.Count);
                        balances[key] = next;
                        applied.Add(new AppliedMovement(
                            movement.Id, movement.Kind, movement.RecipientId, movement.CrateTypeId,
                            movement.Count, next));
                    }
                }

                var finalBalances = BuildBalances(balances, out long totalRemaining);
                return (fit.Status, Outcome.Balanced, new Result(
                    finalBalances, applied.AsReadOnly(), null,
                    totalOpening, totalIssued, totalReturned, totalRemaining));
            }
            catch (OverflowException)
            {
                return (fit.Status, Outcome.Overflow, null);
            }
        }

        private static IReadOnlyList<Balance> BuildBalances(
            SortedDictionary<(string RecipientId, string CrateTypeId), long> balances,
            out long totalRemaining)
        {
            var rows = new List<Balance>(balances.Count);
            long total = 0;
            foreach (var pair in balances)
            {
                rows.Add(new Balance(pair.Key.RecipientId, pair.Key.CrateTypeId, pair.Value));
                total = checked(total + pair.Value);
            }
            totalRemaining = total;
            return rows.AsReadOnly();
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id.Trim(), id, StringComparison.Ordinal);
    }
}
