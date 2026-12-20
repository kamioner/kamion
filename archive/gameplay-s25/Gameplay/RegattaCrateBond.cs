using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaCrateBond
    {
        public enum Outcome { FitBlocked, InvalidData, DuplicateReturn, Settled }
        public enum State { Open, Refunded, Disputed }

        public readonly struct Entry
        {
            public readonly string Id;
            public readonly long Grosz;
            public readonly State Status;

            internal Entry(string id, long grosz, State status)
            {
                Id = id;
                Grosz = grosz;
                Status = status;
            }
        }

        public sealed class Settlement
        {
            public readonly long RefundedGrosz;
            public readonly long DisputedGrosz;
            public readonly long OpenGrosz;
            public readonly IReadOnlyList<Entry> Entries;

            internal Settlement(long refunded, long disputed, long open, List<Entry> entries)
            {
                RefundedGrosz = refunded;
                DisputedGrosz = disputed;
                OpenGrosz = open;
                Entries = entries.AsReadOnly();
            }
        }

        // Returns are an ordered event stream. A duplicate rejects the whole settlement.
        public static (CargoFit.Verdict Fit, Outcome Status, Settlement Result) Settle(
            CargoFit.Feature? declared,
            IReadOnlyList<(string Id, long IssuedGrosz)> manifest,
            IReadOnlyList<(string Id, bool Damaged)> returns,
            long currentRateGrosz)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.FitBlocked, null);

            // The current rate applies only to new issues.
            if (manifest == null || returns == null || currentRateGrosz < 0)
                return (fit, Outcome.InvalidData, null);

            var outstanding = new SortedDictionary<string, long>(StringComparer.Ordinal);
            long open = 0;
            foreach (var crate in manifest)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || outstanding.ContainsKey(crate.Id) ||
                    crate.IssuedGrosz < 0 || crate.IssuedGrosz > long.MaxValue - open)
                    return (fit, Outcome.InvalidData, null);

                outstanding.Add(crate.Id, crate.IssuedGrosz);
                open += crate.IssuedGrosz;
            }

            var entries = new List<Entry>(manifest.Count);
            var received = new HashSet<string>(StringComparer.Ordinal);
            long refunded = 0, disputed = 0;
            foreach (var receipt in returns)
            {
                if (string.IsNullOrWhiteSpace(receipt.Id))
                    return (fit, Outcome.InvalidData, null);
                if (!received.Add(receipt.Id))
                    return (fit, Outcome.DuplicateReturn, null);
                if (!outstanding.TryGetValue(receipt.Id, out long amount))
                    return (fit, Outcome.InvalidData, null);

                outstanding.Remove(receipt.Id);
                open -= amount;
                if (receipt.Damaged) disputed += amount;
                else refunded += amount;
                entries.Add(new Entry(receipt.Id, amount, receipt.Damaged ? State.Disputed : State.Refunded));
            }

            foreach (var crate in outstanding)
                entries.Add(new Entry(crate.Key, crate.Value, State.Open));

            return (fit, Outcome.Settled, new Settlement(refunded, disputed, open, entries));
        }
    }
}
