using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintInsert
    {
        public enum Decision { Unknown, Incompatible, InvalidData, Infeasible, Ready }

        public readonly struct Requirement
        {
            public readonly string Id;
            public readonly long Stock;
            public readonly long PerCopy;

            public Requirement(string id, long stock, long perCopy)
            {
                Id = id;
                Stock = stock;
                PerCopy = perCopy;
            }
        }

        public readonly struct Balance
        {
            public readonly string Id;
            public readonly long Remaining;
            public readonly long Remainder;
            public readonly bool IsLimiting;

            internal Balance(Requirement item, long complete)
            {
                Id = item.Id;
                // The minimum guarantees complete * PerCopy <= Stock.
                Remaining = checked(item.Stock - complete * item.PerCopy);
                Remainder = item.Stock % item.PerCopy;
                IsLimiting = item.Stock / item.PerCopy == complete;
            }
        }

        // A tie with the print run also binds. An empty run needs no assembly.
        public static (Decision Status, long Complete, IReadOnlyList<Balance> Balances) Plan(
            CargoFit.Feature? declared, long printRun, IReadOnlyList<Requirement> required)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit == CargoFit.Verdict.Unknown ? Decision.Unknown : Decision.Incompatible,
                    0, Array.Empty<Balance>());

            if (printRun < 0 || required == null)
                return (Decision.InvalidData, 0, Array.Empty<Balance>());

            long complete = printRun;
            var items = new SortedDictionary<string, Requirement>(StringComparer.Ordinal);
            foreach (var item in required)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Stock < 0 || item.PerCopy <= 0 ||
                    items.ContainsKey(item.Id))
                    return (Decision.InvalidData, 0, Array.Empty<Balance>());

                items.Add(item.Id, item);
                complete = Math.Min(complete, item.Stock / item.PerCopy);
            }

            var balances = new List<Balance>(items.Count);
            foreach (var item in items.Values)
                balances.Add(new Balance(item, complete));

            var status = printRun > 0 && complete == 0 ? Decision.Infeasible : Decision.Ready;
            return (status, complete, balances.AsReadOnly());
        }
    }
}
