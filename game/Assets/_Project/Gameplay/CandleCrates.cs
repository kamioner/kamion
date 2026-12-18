using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CandleCrates
    {
        public enum Operation { Issue, Return }
        public enum Outcome { Issued, Refunded, DuplicateReturn }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly Operation Kind;
            public readonly long DepositGr;

            public Scan(string id, Operation kind, long depositGr = 0)
            {
                Id = id;
                Kind = kind;
                DepositGr = depositGr;
            }
        }

        public sealed class Settlement
        {
            public readonly long RefundedGr;
            public readonly long FrozenGr;
            public readonly IReadOnlyList<(string Id, Outcome Status, long RefundGr)> History;
            public readonly IReadOnlyList<(string Id, long DepositGr)> Outstanding;

            internal Settlement(long refunded, long frozen,
                List<(string, Outcome, long)> history, List<(string, long)> outstanding)
            {
                RefundedGr = refunded;
                FrozenGr = frozen;
                History = history.AsReadOnly();
                Outstanding = outstanding.AsReadOnly();
            }
        }

        // Scan order is authoritative. Only issues carry a positive deposit in PLN grosze.
        public static (CargoFit.Verdict Status, Settlement Result) Replay(
            CargoFit.Feature? declared, IReadOnlyList<string> crateIds, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (crateIds == null) throw new ArgumentNullException(nameof(crateIds));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            // null = never issued, zero = returned, positive = current issue rate.
            var rates = new SortedDictionary<string, long?>(StringComparer.Ordinal);
            foreach (string id in crateIds)
            {
                if (string.IsNullOrWhiteSpace(id) || rates.ContainsKey(id))
                    throw new ArgumentException("Blank or duplicate crate ID.", nameof(crateIds));
                rates.Add(id, null);
            }

            var history = new List<(string, Outcome, long)>();
            long refunded = 0, frozen = 0;
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.Id) || !rates.TryGetValue(scan.Id, out var rate))
                    throw new ArgumentException("Blank or unknown crate ID.", nameof(scans));

                switch (scan.Kind)
                {
                    case Operation.Issue:
                        if (scan.DepositGr <= 0)
                            throw new ArgumentOutOfRangeException(nameof(scans), "Expected a positive deposit.");
                        if (rate > 0)
                            throw new ArgumentException("Crate already issued.", nameof(scans));
                        frozen = checked(frozen + scan.DepositGr);
                        rates[scan.Id] = scan.DepositGr;
                        history.Add((scan.Id, Outcome.Issued, 0));
                        break;

                    case Operation.Return:
                        if (scan.DepositGr != 0)
                            throw new ArgumentException("A return cannot set the rate.", nameof(scans));
                        if (!rate.HasValue)
                            throw new ArgumentException("Return before first issue.", nameof(scans));
                        if (rate == 0)
                        {
                            history.Add((scan.Id, Outcome.DuplicateReturn, 0));
                            break;
                        }
                        refunded = checked(refunded + rate.Value);
                        frozen = checked(frozen - rate.Value);
                        rates[scan.Id] = 0;
                        history.Add((scan.Id, Outcome.Refunded, rate.Value));
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(scans), "Unknown operation.");
                }
            }

            var outstanding = new List<(string, long)>();
            foreach (var entry in rates)
                if (entry.Value > 0)
                    outstanding.Add((entry.Key, entry.Value.Value));

            return (fit.Status, new Settlement(refunded, frozen, history, outstanding));
        }
    }
}
