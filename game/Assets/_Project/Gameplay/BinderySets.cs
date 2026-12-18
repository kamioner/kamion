using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BinderySets
    {
        public readonly struct Balance
        {
            public readonly string Id;
            public readonly int Remaining;
            public readonly long Missing;

            internal Balance(string id, int remaining, long missing)
            {
                Id = id;
                Remaining = remaining;
                Missing = missing;
            }
        }

        public sealed class Result
        {
            public int CompleteBooks { get; }
            public int MissingBooks { get; }
            public IReadOnlyList<Balance> Signatures { get; }

            internal Result(int complete, int printRun, List<Balance> balances)
            {
                CompleteBooks = complete;
                MissingBooks = Math.Max(0, printRun - complete);
                Signatures = balances.AsReadOnly();
            }
        }

        // Both inputs are totals by signature ID. An omitted receipt means zero good copies.
        // The print run determines shortages, without capping the number of possible sets.
        public static (CargoFit.Verdict Status, Result Books) Calculate(
            CargoFit.Feature? declared, int printRun,
            IReadOnlyList<(string Id, int PerBook)> recipe,
            IReadOnlyList<(string Id, int Good)> received)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (printRun <= 0) throw new ArgumentOutOfRangeException(nameof(printRun));
            if (recipe == null) throw new ArgumentNullException(nameof(recipe));
            if (received == null) throw new ArgumentNullException(nameof(received));
            if (recipe.Count == 0) throw new ArgumentException("Empty recipe.", nameof(recipe));

            var required = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var (id, perBook) in recipe)
            {
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                    throw new ArgumentException("Invalid signature ID.", nameof(recipe));
                if (perBook <= 0) throw new ArgumentOutOfRangeException(nameof(recipe));
                required.Add(id, perBook); // Add rejects duplicate definitions.
            }

            var stock = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var (id, good) in received)
            {
                if (id == null || !required.ContainsKey(id))
                    throw new ArgumentException("Unknown signature ID.", nameof(received));
                if (good < 0) throw new ArgumentOutOfRangeException(nameof(received));
                stock.Add(id, good);
            }

            int complete = int.MaxValue;
            foreach (var item in required)
            {
                stock.TryGetValue(item.Key, out int good);
                complete = Math.Min(complete, good / item.Value);
            }

            var balances = new List<Balance>(required.Count);
            foreach (var item in required)
            {
                stock.TryGetValue(item.Key, out int good);
                int remaining = checked(good - complete * item.Value);
                long missing = Math.Max(0L, (long)printRun * item.Value - good);
                balances.Add(new Balance(item.Key, remaining, missing));
            }
            return (status, new Result(complete, printRun, balances));
        }
    }
}
