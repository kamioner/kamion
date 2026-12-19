using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmReaderRoute
    {
        public enum Status { Blocked, InvalidData, Infeasible, Selected }

        public sealed class Reader
        {
            public string Id;
            public IReadOnlyList<string> Formats;
        }

        public sealed class Branch
        {
            public string Id;
            public long DetourMeters, TravelMinutes, OpensAt, ClosesAt, ServiceMinutes;
            public IReadOnlyList<Reader> Readers;
        }

        public readonly struct Route
        {
            public readonly string BranchId, ReaderId;
            public readonly long DetourMeters, Arrival, Start, Finish;

            internal Route(Branch branch, string readerId, long arrival, long start)
            {
                BranchId = branch.Id;
                ReaderId = readerId;
                DetourMeters = branch.DetourMeters;
                Arrival = arrival;
                Start = start;
                Finish = start + branch.ServiceMinutes;
            }
        }

        // Times are absolute simulation minutes. Early arrival permits waiting.
        public static (CargoFit.Verdict Fit, Status State, Route? Choice) Select(
            CargoFit.Feature? declared, long departure, IReadOnlyList<string> requiredFormats,
            IReadOnlyList<Branch> branches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);

            var required = FormatSet(requiredFormats);
            if (departure < 0 || required == null || branches == null)
                return (fit, Status.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Route? best = null;
            foreach (var branch in branches)
            {
                if (branch == null || string.IsNullOrWhiteSpace(branch.Id) || !ids.Add(branch.Id) ||
                    branch.DetourMeters < 0 || branch.TravelMinutes < 0 ||
                    branch.TravelMinutes > long.MaxValue - departure ||
                    branch.OpensAt < 0 || branch.ClosesAt <= branch.OpensAt ||
                    branch.ServiceMinutes <= 0 || branch.Readers == null)
                    return (fit, Status.InvalidData, null);

                long arrival = departure + branch.TravelMinutes;
                long start = Math.Max(arrival, branch.OpensAt);
                if (branch.ServiceMinutes > long.MaxValue - start)
                    return (fit, Status.InvalidData, null);

                // Reader IDs are local to the branch. Validate even late branches.
                var readerIds = new HashSet<string>(StringComparer.Ordinal);
                string chosen = null;
                foreach (var reader in branch.Readers)
                {
                    if (reader == null || string.IsNullOrWhiteSpace(reader.Id) || !readerIds.Add(reader.Id))
                        return (fit, Status.InvalidData, null);

                    var formats = FormatSet(reader.Formats);
                    if (formats == null)
                        return (fit, Status.InvalidData, null);
                    if (required.IsSubsetOf(formats) &&
                        (chosen == null || string.CompareOrdinal(reader.Id, chosen) < 0))
                        chosen = reader.Id;
                }

                if (chosen == null || start + branch.ServiceMinutes > branch.ClosesAt)
                    continue;

                if (!best.HasValue || branch.DetourMeters < best.Value.DetourMeters ||
                    (branch.DetourMeters == best.Value.DetourMeters &&
                     string.CompareOrdinal(branch.Id, best.Value.BranchId) < 0))
                    best = new Route(branch, chosen, arrival, start);
            }
            return (fit, best.HasValue ? Status.Selected : Status.Infeasible, best);
        }

        private static HashSet<string> FormatSet(IReadOnlyList<string> formats)
        {
            if (formats == null || formats.Count == 0) return null;
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (string format in formats)
                if (string.IsNullOrWhiteSpace(format) || !result.Add(format)) return null;
            return result;
        }
    }
}
