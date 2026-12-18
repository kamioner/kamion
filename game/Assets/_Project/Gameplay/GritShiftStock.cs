using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritShiftStock
    {
        public enum Kind { Delivery, Issue }
        public enum Outcome { Unknown, Incompatible, InvalidInput, Shortage, Success }

        public sealed class Result
        {
            public Outcome Status { get; }
            public IReadOnlyList<(string DepotId, long ClosingKg, long OrderKg)> Orders { get; }
            public (string DepotId, string MovementId, long Minute, long MissingKg)? FirstShortage { get; }

            internal Result(Outcome status,
                (string, long, long)[] orders = null,
                (string, string, long, long)? shortage = null)
            {
                Status = status;
                Orders = orders ?? Array.Empty<(string, long, long)>();
                FirstShortage = shortage;
            }
        }

        // All movement IDs are unique across the scenario. Only [fromMinute, toMinute) affects stock.
        public static Result Calculate(CargoFit.Feature? declared, long fromMinute, long toMinute,
            IReadOnlyList<(string Id, long OpeningKg, long TargetKg)> depots,
            IReadOnlyList<(string Id, string DepotId, long Minute, Kind Type, long Kg)> movements)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Unknown ? Outcome.Unknown : Outcome.Incompatible);

            if (fromMinute < 0 || toMinute <= fromMinute || depots == null || depots.Count == 0 || movements == null)
                return new Result(Outcome.InvalidInput);

            var balances = new SortedDictionary<string, (long Kg, long Target)>(StringComparer.Ordinal);
            foreach (var depot in depots)
            {
                if (string.IsNullOrWhiteSpace(depot.Id) || balances.ContainsKey(depot.Id) ||
                    depot.OpeningKg < 0 || depot.TargetKg < 0)
                    return new Result(Outcome.InvalidInput);
                balances.Add(depot.Id, (depot.OpeningKg, depot.TargetKg));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var shift = new List<(string Id, string DepotId, long Minute, Kind Type, long Kg)>();
            foreach (var move in movements)
            {
                if (string.IsNullOrWhiteSpace(move.Id) || !ids.Add(move.Id) ||
                    move.DepotId == null || !balances.ContainsKey(move.DepotId) ||
                    move.Minute < 0 || move.Kg < 0 || (move.Type != Kind.Delivery && move.Type != Kind.Issue))
                    return new Result(Outcome.InvalidInput);
                if (move.Minute >= fromMinute && move.Minute < toMinute)
                    shift.Add(move);
            }

            shift.Sort((a, b) =>
            {
                int time = a.Minute.CompareTo(b.Minute);
                if (time != 0) return time;
                if (a.Type != b.Type) return a.Type == Kind.Delivery ? -1 : 1;
                return string.CompareOrdinal(a.Id, b.Id);
            });

            foreach (var move in shift)
            {
                var balance = balances[move.DepotId];
                if (move.Type == Kind.Delivery)
                {
                    if (move.Kg > long.MaxValue - balance.Kg)
                        return new Result(Outcome.InvalidInput);
                    balance.Kg += move.Kg;
                }
                else
                {
                    if (move.Kg > balance.Kg)
                        return new Result(Outcome.Shortage, shortage:
                            (move.DepotId, move.Id, move.Minute, move.Kg - balance.Kg));
                    balance.Kg -= move.Kg;
                }
                balances[move.DepotId] = balance;
            }

            var orders = new (string, long, long)[balances.Count];
            int index = 0;
            foreach (var entry in balances)
            {
                var balance = entry.Value;
                orders[index++] = (entry.Key, balance.Kg, Math.Max(0L, balance.Target - balance.Kg));
            }
            return new Result(Outcome.Success, orders);
        }
    }
}
