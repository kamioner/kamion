using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateDamageCredit
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly long DepositGr;
            public readonly IReadOnlyList<string> Codes;

            public Crate(string id, long depositGr, IReadOnlyList<string> codes)
            {
                Id = id;
                DepositGr = depositGr;
                Codes = codes;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public long? DeductedGr { get; }
            public long? RefundGr { get; }
            public IReadOnlyList<(string Id, long DeductedGr, long RefundGr)> Priced { get; }
            public IReadOnlyList<string> ReviewIds { get; }

            internal Result(CargoFit.Verdict status, long? deducted, long? refund,
                List<(string, long, long)> priced, List<string> review)
            {
                Status = status;
                DeductedGr = deducted;
                RefundGr = refund;
                Priced = priced.AsReadOnly();
                ReviewIds = review.AsReadOnly();
            }
        }

        public static Result Calculate(CargoFit.Feature? declared, IReadOnlyList<Crate> crates,
            IReadOnlyDictionary<string, long> feesGr)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var priced = new List<(string, long, long)>();
            var review = new List<string>();
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, null, null, priced, review);

            if (crates == null) throw new ArgumentNullException(nameof(crates));
            if (feesGr == null) throw new ArgumentNullException(nameof(feesGr));
            var fees = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var fee in feesGr)
            {
                if (string.IsNullOrWhiteSpace(fee.Key) || fee.Value < 0)
                    throw new ArgumentException("Invalid damage fee.", nameof(feesGr));
                fees.Add(fee.Key, fee.Value);
            }

            var ordered = new SortedDictionary<string, Crate>(StringComparer.Ordinal);
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || crate.DepositGr < 0 || crate.Codes == null)
                    throw new ArgumentException("Invalid crate.", nameof(crates));
                ordered.Add(crate.Id, crate);
            }

            long deducted = 0, refund = 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var crate in ordered.Values)
            {
                seen.Clear();
                long remaining = crate.DepositGr;
                bool unknown = false;
                foreach (var code in crate.Codes)
                {
                    if (string.IsNullOrWhiteSpace(code))
                        throw new ArgumentException("Invalid damage code.", nameof(crates));
                    if (!seen.Add(code)) continue;
                    // Continue checking for unknown codes even after exhausting the deposit.
                    if (fees.TryGetValue(code, out long fee))
                        remaining -= Math.Min(remaining, fee);
                    else
                        unknown = true;
                }

                if (unknown)
                {
                    review.Add(crate.Id);
                    continue;
                }

                long charge = crate.DepositGr - remaining;
                deducted = checked(deducted + charge);
                refund = checked(refund + remaining);
                priced.Add((crate.Id, charge, remaining));
            }
            return new Result(status, deducted, refund, priced, review);
        }
    }
}
