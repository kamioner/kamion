using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ShuttleReturnCages
    {
        public enum Outcome { Unknown, Incompatible, NoSpace, Clear }

        // One cage type with a count. Full cages occupy one place each; empty ones stack.
        public readonly struct CargoLine
        {
            public readonly string CageType;
            public readonly long Count;

            public CargoLine(string cageType, long count)
            {
                CageType = cageType;
                Count = count;
            }
        }

        // One stop in route order: full cages are unloaded first, empty returns picked up after.
        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<CargoLine> UnloadFull;
            public readonly IReadOnlyList<CargoLine> PickupEmpty;

            public Stop(string id, IReadOnlyList<CargoLine> unloadFull, IReadOnlyList<CargoLine> pickupEmpty)
            {
                Id = id;
                UnloadFull = unloadFull;
                PickupEmpty = pickupEmpty;
            }
        }

        public readonly struct StopSummary
        {
            public readonly string Id;
            public readonly IReadOnlyList<CargoLine> Unloaded;
            public readonly IReadOnlyList<CargoLine> PickedUp;
            public readonly long StacksAfter;
            public readonly long PlacesUsedAfter;

            internal StopSummary(string id, IReadOnlyList<CargoLine> unloaded, IReadOnlyList<CargoLine> pickedUp,
                long stacksAfter, long placesUsedAfter)
            {
                Id = id;
                Unloaded = unloaded;
                PickedUp = pickedUp;
                StacksAfter = stacksAfter;
                PlacesUsedAfter = placesUsedAfter;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<StopSummary> Stops { get; }
            // First stop without room for the returned empty cages; null when Clear.
            public string BlockedStopId { get; }
            public string BlockedCageType { get; }
            public long MissingCages { get; }
            public long MissingPlaces { get; }
            public IReadOnlyDictionary<string, long> EmptyByType { get; }
            public long FullOnBoard { get; }

            internal Result(IReadOnlyList<StopSummary> stops, string blockedStopId, string blockedCageType,
                long missingCages, long missingPlaces, SortedDictionary<string, long> emptyByType, long fullOnBoard)
            {
                Stops = stops;
                BlockedStopId = blockedStopId;
                BlockedCageType = blockedCageType;
                MissingCages = missingCages;
                MissingPlaces = missingPlaces;
                EmptyByType = new System.Collections.ObjectModel.ReadOnlyDictionary<string, long>(emptyByType);
                FullOnBoard = fullOnBoard;
            }
        }

        // A non-compatible declaration returns no result. Invalid data throws ArgumentException,
        // unrepresentable totals throw OverflowException. Stops are processed in order: unload first,
        // then pick up, stacking empty cages per type up to stackLimit per place.
        public static (Outcome Status, Result Output) Calculate(
            CargoFit.Feature? declared, long places, long stackLimit,
            IReadOnlyList<CargoLine> initialFull, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);

            if (places < 0) throw new ArgumentOutOfRangeException(nameof(places));
            if (stackLimit < 1) throw new ArgumentOutOfRangeException(nameof(stackLimit));
            if (initialFull == null) throw new ArgumentNullException(nameof(initialFull));
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            var full = new SortedDictionary<string, long>(StringComparer.Ordinal);
            long fullTotal = 0;
            foreach (var line in initialFull)
            {
                if (string.IsNullOrWhiteSpace(line.CageType) || line.Count < 0 || full.ContainsKey(line.CageType))
                    throw new ArgumentException("Expected unique nonblank cage types and nonnegative counts.", nameof(initialFull));
                full.Add(line.CageType, line.Count);
                fullTotal = checked(fullTotal + line.Count);
            }
            if (fullTotal > places)
                throw new ArgumentException("Initial full cages exceed available places.", nameof(initialFull));

            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !stopIds.Add(stop.Id))
                    throw new ArgumentException("Stop IDs must be nonblank and unique.", nameof(stops));
                ValidateLines(stop.UnloadFull, nameof(stops), true);
                ValidateLines(stop.PickupEmpty, nameof(stops), true);
            }

            var stacks = new List<(string Type, long Count)>();
            var summaries = new List<StopSummary>(stops.Count);
            foreach (var stop in stops)
            {
                var unloaded = new List<CargoLine>(stop.UnloadFull.Count);
                foreach (var line in stop.UnloadFull)
                {
                    if (!full.TryGetValue(line.CageType, out long onBoard) || onBoard < line.Count)
                        throw new ArgumentException(
                            "Stop " + stop.Id + " unloads more full cages of type " + line.CageType + " than on board.",
                            nameof(stops));
                    long remaining = onBoard - line.Count;
                    if (remaining == 0) full.Remove(line.CageType); else full[line.CageType] = remaining;
                    fullTotal = checked(fullTotal - line.Count);
                    unloaded.Add(line);
                }

                var picked = new List<CargoLine>(stop.PickupEmpty.Count);
                foreach (var line in stop.PickupEmpty)
                {
                    long remaining = line.Count;
                    // Fill existing stacks of this type first, in the order they were opened.
                    for (int i = 0; i < stacks.Count && remaining > 0; i++)
                    {
                        var stack = stacks[i];
                        if (stack.Type != line.CageType) continue;
                        long take = Math.Min(remaining, stackLimit - stack.Count);
                        if (take <= 0) continue;
                        stacks[i] = (stack.Type, stack.Count + take);
                        remaining -= take;
                    }

                    long freePlaces = places - fullTotal - stacks.Count;
                    long placeable = checked(freePlaces * stackLimit);
                    long placed = Math.Min(remaining, placeable);
                    while (placed > 0)
                    {
                        long take = Math.Min(placed, stackLimit);
                        stacks.Add((line.CageType, take));
                        placed -= take;
                    }

                    long missing = remaining - Math.Min(remaining, placeable);
                    if (missing > 0)
                    {
                        long missingPlaces = checked((missing + stackLimit - 1) / stackLimit);
                        picked.Add(new CargoLine(line.CageType, line.Count - missing));
                        summaries.Add(new StopSummary(stop.Id, unloaded.AsReadOnly(), picked.AsReadOnly(),
                            stacks.Count, checked(fullTotal + stacks.Count)));
                        return (Outcome.NoSpace, Build(stop.Id, line.CageType, missing, missingPlaces,
                            summaries, full, fullTotal, stacks));
                    }
                    picked.Add(line);
                }

                summaries.Add(new StopSummary(stop.Id, unloaded.AsReadOnly(), picked.AsReadOnly(),
                    stacks.Count, checked(fullTotal + stacks.Count)));
            }
            return (Outcome.Clear, Build(null, null, 0, 0, summaries, full, fullTotal, stacks));
        }

        private static void ValidateLines(IReadOnlyList<CargoLine> lines, string paramName, bool positive)
        {
            if (lines == null) throw new ArgumentNullException(paramName);
            var types = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.CageType) || !types.Add(line.CageType) ||
                    line.Count < (positive ? 1 : 0))
                    throw new ArgumentException("Expected unique nonblank cage types and positive counts.", paramName);
            }
        }

        private static Result Build(string blockedStopId, string blockedCageType, long missingCages,
            long missingPlaces, List<StopSummary> summaries,
            SortedDictionary<string, long> full, long fullTotal, List<(string Type, long Count)> stacks)
        {
            var empty = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var stack in stacks)
            {
                empty.TryGetValue(stack.Type, out long count);
                empty[stack.Type] = checked(count + stack.Count);
            }
            return new Result(summaries.AsReadOnly(), blockedStopId, blockedCageType,
                missingCages, missingPlaces, empty, fullTotal);
        }
    }
}
