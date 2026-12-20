using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class HoneyBucketReturn
    {
        public readonly struct Issue
        {
            public readonly string ApiaryId;
            public readonly string BucketNumber;

            public Issue(string apiaryId, string bucketNumber)
            {
                ApiaryId = apiaryId;
                BucketNumber = bucketNumber;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Issue> Returned { get; }
            public IReadOnlyList<Issue> Missing { get; }
            public IReadOnlyList<string> UnknownNumbers { get; }
            public IReadOnlyList<string> CompleteApiaryIds { get; }

            internal Report(List<Issue> returned, List<Issue> missing,
                List<string> unknown, List<string> complete)
            {
                Returned = returned.AsReadOnly();
                Missing = missing.AsReadOnly();
                UnknownNumbers = unknown.AsReadOnly();
                CompleteApiaryIds = complete.AsReadOnly();
            }
        }

        // Numbers are opaque labels, including leading zeros. Blocked trips have no report.
        // For compatible trips invalid input throws, while zero matches is a valid report.
        public static (CargoFit.Verdict Status, Report Report) Reconcile(
            CargoFit.Feature? declared, IReadOnlyList<Issue> issues, IReadOnlyList<string> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (issues == null) throw new ArgumentNullException(nameof(issues));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var numbers = new HashSet<string>(StringComparer.Ordinal);
            var byApiary = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var issue in issues)
            {
                if (string.IsNullOrWhiteSpace(issue.ApiaryId) || string.IsNullOrWhiteSpace(issue.BucketNumber))
                    throw new ArgumentException("Missing apiary ID or bucket number.", nameof(issues));
                if (!numbers.Add(issue.BucketNumber))
                    throw new ArgumentException("Duplicate bucket number.", nameof(issues));
                if (!byApiary.TryGetValue(issue.ApiaryId, out var buckets))
                    byApiary.Add(issue.ApiaryId, buckets = new List<string>());
                buckets.Add(issue.BucketNumber);
            }

            var scanned = new HashSet<string>(StringComparer.Ordinal);
            var unknown = new List<string>();
            foreach (var number in scans)
            {
                if (string.IsNullOrWhiteSpace(number))
                    throw new ArgumentException("Missing scan number.", nameof(scans));
                if (scanned.Add(number) && !numbers.Contains(number)) unknown.Add(number);
            }
            unknown.Sort(StringComparer.Ordinal);

            var returned = new List<Issue>();
            var missing = new List<Issue>();
            var complete = new List<string>();
            foreach (var pair in byApiary)
            {
                int previousMissing = missing.Count;
                pair.Value.Sort(StringComparer.Ordinal);
                foreach (var number in pair.Value)
                {
                    var destination = scanned.Contains(number) ? returned : missing;
                    destination.Add(new Issue(pair.Key, number));
                }
                if (missing.Count == previousMissing) complete.Add(pair.Key);
            }
            return (fit.Status, new Report(returned, missing, unknown, complete));
        }
    }
}
