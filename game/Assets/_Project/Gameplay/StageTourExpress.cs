using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StageTourExpress
    {
        public enum Status { Unknown, Incompatible, InvalidData, Impossible, Planned }

        // All timestamps are whole minutes from the same epoch.
        public sealed class Depot
        {
            public string Id;
            public IReadOnlyDictionary<string, int> Stock;
            public long OutboundMinutes, ReturnMinutes, IssueMinutes;
            public long OpensAt, ClosesAt;
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly string DepotId;
            public readonly long Arrival, IssueStart, IssueEnd, ReturnAt;
            public long WaitMinutes => IssueStart - Arrival;

            internal Result(Status state, string depotId = null, long arrival = 0,
                long issueStart = 0, long issueEnd = 0, long returnAt = 0)
            {
                State = state;
                DepotId = depotId;
                Arrival = arrival;
                IssueStart = issueStart;
                IssueEnd = issueEnd;
                ReturnAt = returnAt;
            }
        }

        public static Result Plan(CargoFit.Feature? declared, long departure, long deadline,
            IReadOnlyDictionary<string, int> missing, IReadOnlyList<Depot> depots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status == CargoFit.Verdict.Incompatible) return new Result(Status.Incompatible);

            var invalid = new Result(Status.InvalidData);
            if (departure < 0 || deadline < departure || depots == null ||
                !ValidItems(missing) || missing.Count == 0) return invalid;
            foreach (var item in missing)
                if (item.Value == 0) return invalid;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var stock = new Dictionary<string, int>(StringComparer.Ordinal);
            var best = new Result(Status.Impossible);
            foreach (var depot in depots)
            {
                if (depot == null || string.IsNullOrWhiteSpace(depot.Id) || !ids.Add(depot.Id) ||
                    depot.OutboundMinutes < 0 || depot.ReturnMinutes < 0 || depot.IssueMinutes < 0 ||
                    depot.OpensAt < 0 || depot.ClosesAt < depot.OpensAt || !ValidItems(depot.Stock))
                    return invalid;

                // The caller's dictionary may use case-insensitive lookup.
                stock.Clear();
                foreach (var item in depot.Stock) stock.Add(item.Key, item.Value);
                if (!HasAll(stock, missing)) continue;

                try
                {
                    long arrival = checked(departure + depot.OutboundMinutes);
                    long start = Math.Max(arrival, depot.OpensAt);
                    if (start >= depot.ClosesAt) continue;
                    long end = checked(start + depot.IssueMinutes);
                    if (end > depot.ClosesAt) continue;
                    long back = checked(end + depot.ReturnMinutes);
                    if (back > deadline) continue;
                    if (best.State != Status.Planned || back < best.ReturnAt ||
                        (back == best.ReturnAt && string.CompareOrdinal(depot.Id, best.DepotId) < 0))
                        best = new Result(Status.Planned, depot.Id, arrival, start, end, back);
                }
                catch (OverflowException)
                {
                    return invalid;
                }
            }
            return best;
        }

        private static bool ValidItems(IReadOnlyDictionary<string, int> items)
        {
            if (items == null) return false;
            foreach (var item in items)
                if (string.IsNullOrWhiteSpace(item.Key) || item.Value < 0) return false;
            return true;
        }

        private static bool HasAll(Dictionary<string, int> stock, IReadOnlyDictionary<string, int> missing)
        {
            foreach (var item in missing)
                if (!stock.TryGetValue(item.Key, out int count) || count < item.Value) return false;
            return true;
        }
    }
}
