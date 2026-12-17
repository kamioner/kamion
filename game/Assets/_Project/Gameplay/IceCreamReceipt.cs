using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IceCreamReceipt
    {
        public enum Status { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Scan
        {
            public readonly string Id;
            public readonly IReadOnlyList<(string Flavor, long Accepted, long Refused)> Lines;

            public Scan(string id, params (string Flavor, long Accepted, long Refused)[] lines)
            {
                Id = id;
                Lines = lines;
            }
        }

        public sealed class Result
        {
            public Status Outcome { get; }
            public IReadOnlyDictionary<string, long> Refusals { get; }
            public IReadOnlyDictionary<string, long> Shortages { get; }
            public IReadOnlyDictionary<string, long> Surpluses { get; }

            internal Result(Status outcome, SortedDictionary<string, long> refusals = null,
                SortedDictionary<string, long> shortages = null, SortedDictionary<string, long> surpluses = null)
            {
                Outcome = outcome;
                Refusals = refusals ?? Quantities();
                Shortages = shortages ?? Quantities();
                Surpluses = surpluses ?? Quantities();
            }
        }

        static SortedDictionary<string, long> Quantities() =>
            new SortedDictionary<string, long>(StringComparer.Ordinal);

        // A missing flavor on either side counts as zero. Only positive differences are reported.
        public static Result Compare(CargoFit.Feature? declared,
            IReadOnlyDictionary<string, long> notice, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);
            if (notice == null || scans == null) return new Result(Status.InvalidInput);

            var expected = Quantities();
            foreach (var item in notice)
            {
                if (string.IsNullOrWhiteSpace(item.Key) || item.Value < 0 || expected.ContainsKey(item.Key))
                    return new Result(Status.InvalidInput);
                expected.Add(item.Key, item.Value);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var received = Quantities();
            var refusals = Quantities();
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.Id) || !ids.Add(scan.Id) || scan.Lines == null)
                    return new Result(Status.InvalidInput);

                foreach (var (flavor, accepted, refused) in scan.Lines)
                {
                    if (string.IsNullOrWhiteSpace(flavor) || accepted < 0 || refused < 0)
                        return new Result(Status.InvalidInput);

                    received.TryGetValue(flavor, out long total);
                    if (long.MaxValue - total - accepted < refused)
                        return new Result(Status.InvalidInput);
                    received[flavor] = total + accepted + refused;
                    if (refused > 0)
                    {
                        refusals.TryGetValue(flavor, out long previous);
                        refusals[flavor] = previous + refused;
                    }
                }
            }

            if (expected.Count == 0 && received.Count == 0) return new Result(Status.NoSolution);

            var shortages = Quantities();
            var surpluses = Quantities();
            foreach (var item in expected)
            {
                received.TryGetValue(item.Key, out long actual);
                if (actual < item.Value) shortages.Add(item.Key, item.Value - actual);
            }
            foreach (var item in received)
            {
                expected.TryGetValue(item.Key, out long planned);
                if (item.Value > planned) surpluses.Add(item.Key, item.Value - planned);
            }
            return new Result(Status.Success, refusals, shortages, surpluses);
        }
    }
}
