using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakRepair
    {
        public enum Action { Open, Close }

        public readonly struct Report
        {
            public readonly long Minute;
            public readonly string HullId;
            public readonly string Code;
            public readonly Action Change;

            public Report(long minute, string hullId, string code, Action change)
            {
                Minute = minute;
                HullId = hullId;
                Code = code;
                Change = change;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<string> Ready { get; }
            public IReadOnlyList<(string HullId, IReadOnlyList<string> ActiveCodes)> Waiting { get; }

            internal Plan(List<string> ready, List<(string, IReadOnlyList<string>)> waiting)
            {
                Ready = ready.AsReadOnly();
                Waiting = waiting.AsReadOnly();
            }
        }

        // Complete log for this batch, initially clear. Equal minutes retain input order.
        // Malformed data throws only after the pallet check passes.
        public static (CargoFit.Verdict Status, Plan Plan) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<string> returned, IReadOnlyList<Report> reports)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (returned == null) throw new ArgumentNullException(nameof(returned));
            if (reports == null) throw new ArgumentNullException(nameof(reports));

            var faults = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (string id in returned)
            {
                if (string.IsNullOrWhiteSpace(id) || faults.ContainsKey(id))
                    throw new ArgumentException("Expected unique nonblank hull IDs.", nameof(returned));
                faults.Add(id, new SortedSet<string>(StringComparer.Ordinal));
            }

            long previous = 0;
            foreach (var report in reports)
            {
                if (report.Minute < previous)
                    throw new ArgumentOutOfRangeException(nameof(reports), "Expected nonnegative minutes in order.");
                previous = report.Minute;
                if (string.IsNullOrWhiteSpace(report.HullId) || string.IsNullOrWhiteSpace(report.Code) ||
                    !faults.TryGetValue(report.HullId, out var codes))
                    throw new ArgumentException("Expected a returned hull and a nonblank code.", nameof(reports));

                // Repeated signals set the same state, never increment a counter.
                switch (report.Change)
                {
                    case Action.Open: codes.Add(report.Code); break;
                    case Action.Close: codes.Remove(report.Code); break;
                    default: throw new ArgumentOutOfRangeException(nameof(reports), "Unknown action.");
                }
            }

            var ready = new List<string>();
            var waiting = new List<(string, IReadOnlyList<string>)>();
            foreach (var hull in faults)
            {
                if (hull.Value.Count == 0) ready.Add(hull.Key);
                else waiting.Add((hull.Key, new List<string>(hull.Value).AsReadOnly()));
            }
            return (fit.Status, new Plan(ready, waiting));
        }
    }
}
