using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DairyRows
    {
        public enum Outcome { NotChecked, InvalidInput, Clear, Blocked }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string StoreId;

            public Pallet(string id, string storeId)
            {
                Id = id;
                StoreId = storeId;
            }
        }

        // Each store occurs once. StopNumber is one-based and present only for Blocked.
        public static (CargoFit.Verdict Fit, Outcome Status, int? StopNumber,
            string StoreId, IReadOnlyList<string> BlockerIds) Check(
            IReadOnlyList<Pallet> fromDoor, IReadOnlyList<string> stores, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Outcome.NotChecked, null, null, Array.Empty<string>());

            var invalid = (fit.Status, Outcome.InvalidInput, (int?)null, (string)null, Array.Empty<string>());
            if (fromDoor == null || stores == null || stores.Count <= 0 || fromDoor.Count < stores.Count)
                return invalid;

            var destinations = new HashSet<string>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var last = new Dictionary<string, int>(StringComparer.Ordinal);
            var remaining = new Stack<Pallet>();
            for (int i = fromDoor.Count - 1; i >= 0; --i)
            {
                var pallet = fromDoor[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id) ||
                    string.IsNullOrWhiteSpace(pallet.StoreId))
                    return invalid;

                if (destinations.Add(pallet.StoreId))
                    last.Add(pallet.StoreId, i);
                remaining.Push(pallet);
            }

            foreach (string store in stores)
                if (!destinations.Remove(store)) return invalid;
            if (destinations.Count != 0) return invalid;

            // Up to the first blockage only a contiguous prefix has left the truck.
            for (int i = 0; i < stores.Count; ++i)
            {
                string store = stores[i];
                var blockers = new List<string>();
                while (fromDoor.Count - remaining.Count <= last[store])
                {
                    var pallet = remaining.Pop();
                    if (pallet.StoreId != store) blockers.Add(pallet.Id);
                }
                if (blockers.Count != 0)
                    return (fit.Status, Outcome.Blocked, checked(i + 1), store, blockers.AsReadOnly());
            }
            return (fit.Status, Outcome.Clear, null, null, Array.Empty<string>());
        }
    }
}
