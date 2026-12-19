using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class FlaxOilReturns
    {
        public enum Kind { Issue, Return }
        public enum Status { Completed, InvalidData, ExcessReturn }

        public readonly struct Farm
        {
            public readonly string Id;
            public readonly long OpeningDebt;

            public Farm(string id, long openingDebt)
            {
                Id = id;
                OpeningDebt = openingDebt;
            }
        }

        public readonly struct Operation
        {
            public readonly string Id;
            public readonly string FarmId;
            public readonly Kind Type;
            public readonly long Crates;

            public Operation(string id, string farmId, Kind type, long crates)
            {
                Id = id;
                FarmId = farmId;
                Type = type;
                Crates = crates;
            }
        }

        public sealed class Result
        {
            public Status State { get; }
            // Zero-based index of the first rejected operation, if applicable.
            public int? OperationIndex { get; }
            public string OperationId { get; }
            // Only completed ledgers expose balances.
            public IReadOnlyDictionary<string, long> DebtByFarm { get; }
            public bool FullyReturned { get; }

            internal Result(Status state, int? index = null, string id = null)
            {
                State = state;
                OperationIndex = index;
                OperationId = id;
            }

            internal Result(SortedDictionary<string, long> debts)
            {
                State = Status.Completed;
                DebtByFarm = new ReadOnlyDictionary<string, long>(debts);
                foreach (long debt in debts.Values)
                    if (debt != 0) return;
                FullyReturned = true;
            }
        }

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id.Trim() == id;

        public static (CargoFit.Verdict Verdict, Result Outcome) Replay(
            CargoFit.Feature? declared, IReadOnlyList<Farm> farms, IReadOnlyList<Operation> operations)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);
            if (farms == null || farms.Count == 0 || operations == null)
                return (verdict, new Result(Status.InvalidData));

            var debts = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var farm in farms)
            {
                if (!ValidId(farm.Id) || farm.OpeningDebt < 0 || debts.ContainsKey(farm.Id))
                    return (verdict, new Result(Status.InvalidData));
                debts.Add(farm.Id, farm.OpeningDebt);
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < operations.Count; i++)
            {
                var op = operations[i];
                if (!ValidId(op.Id) || !ids.Add(op.Id) || !ValidId(op.FarmId) ||
                    !debts.TryGetValue(op.FarmId, out long debt) || op.Crates <= 0 ||
                    (op.Type != Kind.Issue && op.Type != Kind.Return) ||
                    (op.Type == Kind.Issue && op.Crates > long.MaxValue - debt))
                    return (verdict, new Result(Status.InvalidData, i, op.Id));

                if (op.Type == Kind.Return && op.Crates > debt)
                    return (verdict, new Result(Status.ExcessReturn, i, op.Id));

                debts[op.FarmId] = op.Type == Kind.Issue ? debt + op.Crates : debt - op.Crates;
            }
            return (verdict, new Result(debts));
        }
    }
}
