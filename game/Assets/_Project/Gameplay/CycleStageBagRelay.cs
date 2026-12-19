using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageBagRelay
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, InProgress, Complete }

        public sealed class Bag
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Route;
            public string Recipient => Route[3];

            public Bag(string id, string start, string vehicle, string finish, string recipient)
            {
                Id = id;
                Route = Array.AsReadOnly(new[] { start, vehicle, finish, recipient });
            }
        }

        public sealed class Scan
        {
            public readonly long Minute;
            public readonly string BagId, From, To, Recipient;

            public Scan(long minute, string bagId, string from, string to, string recipient)
            {
                Minute = minute;
                BagId = bagId;
                From = from;
                To = to;
                Recipient = recipient;
            }
        }

        public sealed class State
        {
            public readonly Bag Bag;
            public readonly IReadOnlyList<Scan> History;
            public string Holder => Bag.Route[History.Count];
            public bool Delivered => History.Count == Bag.Route.Count - 1;

            internal State(Bag bag, List<Scan> history)
            {
                Bag = bag;
                History = history.AsReadOnly();
            }
        }

        public sealed class Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<State> States;
            // Zero-based index distinguishes a rejected null scan from no rejection.
            public readonly int? RejectedIndex;
            public readonly Scan Rejected;

            internal Result(CargoFit.Verdict fit, Outcome status,
                IReadOnlyList<State> states = null, int? index = null, Scan rejected = null)
            {
                Fit = fit;
                Status = status;
                States = states;
                RejectedIndex = index;
                Rejected = rejected;
            }
        }

        public static Result Replay(CargoFit.Feature? declared, IReadOnlyList<Bag> bags,
            IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);
            if (bags == null || scans == null || bags.Count == 0)
                return new Result(fit, Outcome.InvalidData);

            var routes = new SortedDictionary<string, Bag>(StringComparer.Ordinal);
            var histories = new Dictionary<string, List<Scan>>(StringComparer.Ordinal);
            var holders = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bag in bags)
            {
                if (bag == null || string.IsNullOrWhiteSpace(bag.Id) || routes.ContainsKey(bag.Id))
                    return new Result(fit, Outcome.InvalidData);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var id in bag.Route)
                    if (string.IsNullOrWhiteSpace(id) || !seen.Add(id))
                        return new Result(fit, Outcome.InvalidData);
                holders.UnionWith(seen);
                routes.Add(bag.Id, bag);
                histories.Add(bag.Id, new List<Scan>());
            }

            Result Snapshot(Outcome status, int? index = null, Scan rejected = null)
            {
                var states = new List<State>(routes.Count);
                foreach (var bag in routes.Values)
                    states.Add(new State(bag, histories[bag.Id]));
                return new Result(fit, status, states.AsReadOnly(), index, rejected);
            }

            long previous = 0;
            int remaining = routes.Count;
            for (int i = 0; i < scans.Count; i++)
            {
                var scan = scans[i];
                if (scan == null || scan.Minute < previous || scan.BagId == null ||
                    !routes.TryGetValue(scan.BagId, out var bag) ||
                    !holders.Contains(scan.From) || !holders.Contains(scan.To) ||
                    !holders.Contains(scan.Recipient))
                    return Snapshot(Outcome.InvalidData, i, scan);

                var history = histories[bag.Id];
                int step = history.Count;
                if (step == bag.Route.Count - 1 || scan.From != bag.Route[step] ||
                    scan.To != bag.Route[step + 1] || scan.Recipient != bag.Recipient)
                    return Snapshot(Outcome.Infeasible, i, scan);

                history.Add(scan);
                previous = scan.Minute;
                if (history.Count == bag.Route.Count - 1) remaining--;
            }
            return Snapshot(remaining == 0 ? Outcome.Complete : Outcome.InProgress);
        }
    }
}
