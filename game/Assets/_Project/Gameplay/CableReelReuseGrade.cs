using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CableReelReuseGrade
    {
        public enum Outcome { NotEvaluated, InvalidData, MissingCableType, NoReel, Selected }

        public readonly struct Limit
        {
            public readonly string CableType;
            public readonly string Model;
            public readonly int Meters;

            public Limit(string cableType, string model, int meters)
            {
                CableType = cableType;
                Model = model;
                Meters = meters;
            }
        }

        // Inventory contains empty reels. A blocked reel is not free for winding.
        public readonly struct Reel
        {
            public readonly string Id;
            public readonly string Model;
            public readonly bool IsFree;
            public readonly bool IsServiceable;

            public Reel(string id, string model, bool isFree, bool isServiceable)
            {
                Id = id;
                Model = model;
                IsFree = isFree;
                IsServiceable = isServiceable;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, string ReelId, int CapacityMeters) Select(
            CargoFit.Feature? declared, string cableType, int meters,
            IReadOnlyList<Limit> limits, IReadOnlyList<Reel> inventory)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, null, 0);

            var invalid = (fit, Outcome.InvalidData, (string)null, 0);
            if (string.IsNullOrWhiteSpace(cableType) || meters <= 0 || limits == null || inventory == null)
                return invalid;

            var capacities = new Dictionary<(string Type, string Model), int>();
            bool knownType = false;
            foreach (var limit in limits)
            {
                if (string.IsNullOrWhiteSpace(limit.CableType) || string.IsNullOrWhiteSpace(limit.Model) ||
                    limit.Meters <= 0 || !capacities.TryAdd((limit.CableType, limit.Model), limit.Meters))
                    return invalid;
                knownType |= limit.CableType == cableType;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            int bestCapacity = 0;
            foreach (var reel in inventory)
            {
                if (string.IsNullOrWhiteSpace(reel.Id) || string.IsNullOrWhiteSpace(reel.Model) || !ids.Add(reel.Id))
                    return invalid;
                if (!reel.IsFree || !reel.IsServiceable ||
                    !capacities.TryGetValue((cableType, reel.Model), out int capacity) || capacity < meters)
                    continue;

                // Direct comparisons also handle Int32.MaxValue without arithmetic.
                if (bestId == null || capacity < bestCapacity ||
                    (capacity == bestCapacity && string.CompareOrdinal(reel.Id, bestId) < 0))
                {
                    bestId = reel.Id;
                    bestCapacity = capacity;
                }
            }

            if (!knownType) return (fit, Outcome.MissingCableType, null, 0);
            if (bestId == null) return (fit, Outcome.NoReel, null, 0);
            return (fit, Outcome.Selected, bestId, bestCapacity);
        }
    }
}
