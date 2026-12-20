using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CurlingRearUnload
    {
        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Feasible }

        public readonly struct Pallet
        {
            public string Id { get; }
            public string StopId { get; }

            public Pallet(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public readonly struct Blockage
        {
            public int StopIndex { get; }
            public string StopId { get; }
            public string BlockedPalletId { get; }
            public string BlockingPalletId { get; }
            public int BlockedDepthFromRear { get; }

            public Blockage(int stopIndex, string stopId, string blockedPalletId,
                string blockingPalletId, int blockedDepthFromRear)
            {
                StopIndex = stopIndex;
                StopId = stopId;
                BlockedPalletId = blockedPalletId;
                BlockingPalletId = blockingPalletId;
                BlockedDepthFromRear = blockedDepthFromRear;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<string> UnloadedPalletIds { get; }
            public Blockage? FirstBlock { get; }

            internal Plan(List<string> unloadedPalletIds, Blockage? firstBlock)
            {
                UnloadedPalletIds = unloadedPalletIds.AsReadOnly();
                FirstBlock = firstBlock;
            }
        }

        // Checks whether a rear-unloaded (LIFO) trailer can serve scheduled hall stops.
        // Index 0 is at the front bulkhead; index Count - 1 is at the rear doors (top of stack).
        // Unloads pallets matching the current stop from the rear until none remain or another stop blocks them.
        public static (CargoFit.Verdict Fit, Outcome Status, Plan Result) Check(
            CargoFit.Feature? declared,
            IReadOnlyList<string> stops,
            IReadOnlyList<Pallet> palletsFrontToRear)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (stops == null || palletsFrontToRear == null)
                return (fit, Outcome.InvalidData, null);

            // Validate all stops and pallets before simulating unloading.
            var remainingByStop = new Dictionary<string, int>(stops.Count, StringComparer.Ordinal);
            for (int i = 0; i < stops.Count; i++)
            {
                string stopId = stops[i];
                if (string.IsNullOrWhiteSpace(stopId) || remainingByStop.ContainsKey(stopId))
                    return (fit, Outcome.InvalidData, null);
                remainingByStop.Add(stopId, 0);
            }

            var palletIds = new HashSet<string>(palletsFrontToRear.Count, StringComparer.Ordinal);
            for (int i = 0; i < palletsFrontToRear.Count; i++)
            {
                Pallet pallet = palletsFrontToRear[i];
                if (string.IsNullOrWhiteSpace(pallet.Id) || !palletIds.Add(pallet.Id))
                    return (fit, Outcome.InvalidData, null);
                if (string.IsNullOrWhiteSpace(pallet.StopId) ||
                    !remainingByStop.TryGetValue(pallet.StopId, out int count))
                    return (fit, Outcome.InvalidData, null);
                remainingByStop[pallet.StopId] = checked(count + 1);
            }

            var unloaded = new List<string>(palletsFrontToRear.Count);
            int top = palletsFrontToRear.Count - 1;

            for (int stopIndex = 0; stopIndex < stops.Count; stopIndex++)
            {
                string stopId = stops[stopIndex];
                int pending = remainingByStop[stopId];
                while (pending > 0)
                {
                    Pallet rear = palletsFrontToRear[top];
                    if (string.Equals(rear.StopId, stopId, StringComparison.Ordinal))
                    {
                        unloaded.Add(rear.Id);
                        top = checked(top - 1);
                        pending = checked(pending - 1);
                        remainingByStop[stopId] = pending;
                        continue;
                    }

                    // The rear pallet belongs to a different stop, blocking deeper pallets for stopId.
                    int blockedIndex = -1;
                    for (int i = top - 1; i >= 0; i--)
                    {
                        if (string.Equals(palletsFrontToRear[i].StopId, stopId, StringComparison.Ordinal))
                        {
                            blockedIndex = i;
                            break;
                        }
                    }

                    var blockage = new Blockage(
                        stopIndex,
                        stopId,
                        palletsFrontToRear[blockedIndex].Id,
                        rear.Id,
                        checked(top - blockedIndex));
                    return (fit, Outcome.Infeasible, new Plan(unloaded, blockage));
                }
            }

            return (fit, Outcome.Feasible, new Plan(unloaded, null));
        }
    }
}
