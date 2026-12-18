using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintReturns
    {
        public enum Decision { Settled, UnknownPair, Excess }

        public readonly struct Package
        {
            public readonly string Id, PointId, IssueId;
            public readonly long Copies;

            public Package(string id, string pointId, string issueId, long copies)
            {
                Id = id;
                PointId = pointId;
                IssueId = issueId;
                Copies = copies;
            }
        }

        public readonly struct Group
        {
            public readonly string PointId, IssueId;
            public readonly long Delivered, Returned;
            public readonly Decision Status;
            public long Accepted => Status == Decision.Settled ? Returned : 0;
            public long? Remaining => Status == Decision.Settled ? Delivered - Returned : (long?)null;

            internal Group(string point, string issue, long delivered, long returned)
            {
                PointId = point;
                IssueId = issue;
                Delivered = delivered;
                Returned = returned;
                Status = delivered == 0 ? Decision.UnknownPair :
                    returned > delivered ? Decision.Excess : Decision.Settled;
            }
        }

        // Invalid input throws. A valid but excessive return holds only its own pair.
        public static (CargoFit.Verdict Status, IReadOnlyList<Group> Groups) Check(
            CargoFit.Feature? declared, IEnumerable<Package> deliveries, IEnumerable<Package> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Array.Empty<Group>());

            var totals = new Dictionary<(string Point, string Issue), (long Delivered, long Returned)>();
            Add(deliveries, false, nameof(deliveries));
            Add(returns, true, nameof(returns));

            var groups = new List<Group>(totals.Count);
            foreach (var pair in totals)
                groups.Add(new Group(pair.Key.Point, pair.Key.Issue,
                    pair.Value.Delivered, pair.Value.Returned));

            groups.Sort((a, b) =>
            {
                int point = string.CompareOrdinal(a.PointId, b.PointId);
                return point != 0 ? point : string.CompareOrdinal(a.IssueId, b.IssueId);
            });
            return (fit, groups.AsReadOnly());

            void Add(IEnumerable<Package> packages, bool returning, string parameter)
            {
                if (packages == null) throw new ArgumentNullException(parameter);
                // Delivery and return documents have separate ID sequences.
                var ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (var package in packages)
                {
                    if (string.IsNullOrWhiteSpace(package.Id) ||
                        string.IsNullOrWhiteSpace(package.PointId) ||
                        string.IsNullOrWhiteSpace(package.IssueId) || !ids.Add(package.Id))
                        throw new ArgumentException("Missing ID or duplicate package ID.", parameter);
                    if (package.Copies <= 0)
                        throw new ArgumentOutOfRangeException(parameter, "Expected positive copies.");

                    var key = (package.PointId, package.IssueId);
                    totals.TryGetValue(key, out var sum);
                    checked
                    {
                        if (returning) sum.Returned += package.Copies;
                        else sum.Delivered += package.Copies;
                    }
                    totals[key] = sum;
                }
            }
        }
    }
}
