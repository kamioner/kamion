using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class CurlingSpareStones
    {
        public enum Kind { Delivery, Withdrawal }

        // Stones is the total contents of the delivered crates or the requested quantity.
        public readonly struct Entry
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly Kind Operation;
            public readonly long Stones;

            public Entry(string id, long minute, Kind operation, long stones)
            {
                Id = id;
                Minute = minute;
                Operation = operation;
                Stones = stones;
            }
        }

        public readonly struct Result
        {
            public readonly Entry? FirstShortage;
            public readonly long FirstMissing;
            public readonly long AdditionalInitialStones;
            public bool Feasible => !FirstShortage.HasValue;

            internal Result(Entry? first, long missing, long additional)
            {
                FirstShortage = first;
                FirstMissing = missing;
                AdditionalInitialStones = additional;
            }
        }

        // Invalid plans throw argument exceptions. A valid interrupted turn still has a result.
        public static (CargoFit.Verdict Status, Result? Plan) Evaluate(
            CargoFit.Feature? declared, long initialStones, IReadOnlyList<Entry> entries)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (initialStones < 0) throw new ArgumentOutOfRangeException(nameof(initialStones));
            if (entries == null) throw new ArgumentNullException(nameof(entries));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in entries)
            {
                if (string.IsNullOrWhiteSpace(e.Id) || !ids.Add(e.Id))
                    throw new ArgumentException("Expected unique nonblank event IDs.", nameof(entries));
                if (e.Minute < 0 || e.Stones <= 0 ||
                    (e.Operation != Kind.Delivery && e.Operation != Kind.Withdrawal))
                    throw new ArgumentOutOfRangeException(nameof(entries));
            }

            Entry? first = null;
            long missing = 0, additional = 0, balance = initialStones;
            // Stable ordering preserves input order within each phase of a minute.
            foreach (var e in entries.OrderBy(x => x.Minute).ThenBy(x => x.Operation == Kind.Withdrawal))
            {
                checked
                {
                    balance += e.Operation == Kind.Delivery ? e.Stones : -e.Stones;
                    if (balance >= 0) continue;
                    if (!first.HasValue)
                    {
                        first = e;
                        missing = -balance;
                    }
                    // Carry unmet demand forward. Every prefix needs at least this much extra.
                    additional = Math.Max(additional, -balance);
                }
            }
            return (status, new Result(first, missing, additional));
        }
    }
}
