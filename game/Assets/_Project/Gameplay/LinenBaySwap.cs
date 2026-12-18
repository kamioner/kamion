using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenBaySwap
    {
        public enum Outcome { NotEvaluated, InvalidData, Completed, InsufficientClean, ReturnsFull }

        public readonly struct Visit
        {
            public readonly string SiteId;
            public readonly int Deliver, Collect;

            public Visit(string siteId, int deliver, int collect)
            {
                SiteId = siteId;
                Deliver = deliver;
                Collect = collect;
            }
        }

        public readonly struct State
        {
            public readonly string SiteId;
            public readonly int Clean, Returns;

            internal State(string siteId, int clean, int returns)
            {
                SiteId = siteId;
                Clean = clean;
                Returns = returns;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<State> States { get; }
            // Zero-based route index. Only an infeasible visit has an index.
            public int? FailedIndex { get; }
            public string FailedSiteId { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, List<State> states = null,
                int? failedIndex = null, string failedSiteId = null)
            {
                Fit = fit;
                Status = status;
                States = states == null ? Array.Empty<State>() : (IReadOnlyList<State>)states.AsReadOnly();
                FailedIndex = failedIndex;
                FailedSiteId = failedSiteId;
            }
        }

        // All quantities are pallets. Site definitions are unique, visits are ordered events.
        public static Result Simulate(CargoFit.Feature? declared, int cleanCapacity, int returnCapacity,
            int initialClean, int initialReturns, IReadOnlyList<string> siteIds, IReadOnlyList<Visit> route)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            if (initialClean < 0 || initialClean > cleanCapacity ||
                initialReturns < 0 || initialReturns > returnCapacity || siteIds == null || route == null)
                return new Result(fit, Outcome.InvalidData);

            var sites = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in siteIds)
                if (string.IsNullOrWhiteSpace(id) || !sites.Add(id))
                    return new Result(fit, Outcome.InvalidData);

            // Validate the entire manifest before reporting any operational failure.
            foreach (var visit in route)
                if (!sites.Contains(visit.SiteId) || visit.Deliver < 0 || visit.Collect < 0)
                    return new Result(fit, Outcome.InvalidData);

            int clean = initialClean, returns = initialReturns;
            var states = new List<State>();
            for (int i = 0; i < route.Count; i++)
            {
                var visit = route[i];
                if (visit.Deliver > clean)
                    return new Result(fit, Outcome.InsufficientClean, states, i, visit.SiteId);
                if (visit.Collect > returnCapacity - returns)
                    return new Result(fit, Outcome.ReturnsFull, states, i, visit.SiteId);

                clean -= visit.Deliver;
                returns += visit.Collect;
                states.Add(new State(visit.SiteId, clean, returns));
            }
            return new Result(fit, Outcome.Completed, states);
        }
    }
}
