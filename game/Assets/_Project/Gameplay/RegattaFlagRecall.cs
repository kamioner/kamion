using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaFlagRecall
    {
        public enum Movement { Issue, Return }
        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Success }

        public readonly struct Entry
        {
            public readonly string BatchId;
            public readonly string StationId;
            public readonly Movement Kind;
            public readonly long Quantity;

            public Entry(string batchId, string stationId, Movement kind, long quantity)
            {
                BatchId = batchId;
                StationId = stationId;
                Kind = kind;
                Quantity = quantity;
            }
        }

        // History defines the known batches. A fully returned batch has an empty pickup list.
        public static (CargoFit.Verdict Fit, Outcome Status,
            IReadOnlyList<(string StationId, long Quantity)> Pickups) Resolve(
            CargoFit.Feature? declared, string batchId, IReadOnlyList<Entry> history)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);
            if (string.IsNullOrWhiteSpace(batchId) || history == null)
                return (fit, Outcome.InvalidData, null);

            var balances = new Dictionary<(string Batch, string Station), long>();
            foreach (var entry in history)
            {
                if (string.IsNullOrWhiteSpace(entry.BatchId) ||
                    string.IsNullOrWhiteSpace(entry.StationId) || entry.Quantity <= 0)
                    return (fit, Outcome.InvalidData, null);

                var key = (entry.BatchId, entry.StationId);
                balances.TryGetValue(key, out long current);
                switch (entry.Kind)
                {
                    case Movement.Issue:
                        if (entry.Quantity > long.MaxValue - current)
                            return (fit, Outcome.InvalidData, null);
                        balances[key] = current + entry.Quantity;
                        break;
                    case Movement.Return:
                        if (entry.Quantity > current)
                            return (fit, Outcome.Infeasible, null);
                        balances[key] = current - entry.Quantity;
                        break;
                    default:
                        return (fit, Outcome.InvalidData, null);
                }
            }

            bool found = false;
            var pickups = new List<(string StationId, long Quantity)>();
            foreach (var pair in balances)
            {
                if (pair.Key.Batch != batchId) continue;
                found = true;
                if (pair.Value > 0) pickups.Add((pair.Key.Station, pair.Value));
            }
            if (!found) return (fit, Outcome.InvalidData, null);

            pickups.Sort((x, y) => string.CompareOrdinal(x.StationId, y.StationId));
            return (fit, Outcome.Success, pickups.AsReadOnly());
        }
    }
}
