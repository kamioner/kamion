using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>
    /// Selects the detour gap on a fixed route for an additional palletized library pickup
    /// using a directed travel-time matrix in continuous simulation minutes.
    /// </summary>
    public static class LibraryRunDetour
    {
        public readonly struct DriveTime
        {
            public readonly string From;
            public readonly string To;
            public readonly long Minutes;

            public DriveTime(string from, string to, long minutes)
            {
                From = from;
                To = to;
                Minutes = minutes;
            }
        }

        public enum Outcome
        {
            Inserted,
            Refused
        }

        public readonly struct Insertion
        {
            public readonly int GapIndex;
            public readonly string AfterStopId;
            public readonly string PickupId;
            public readonly string BeforeStopId;
            public readonly long DirectMinutes;
            public readonly long ToPickupMinutes;
            public readonly long FromPickupMinutes;
            public readonly long DetourMinutes;
            public readonly long AddedMinutes;
            public readonly long RemainingReserveMinutes;

            internal Insertion(
                int gapIndex,
                string afterStopId,
                string pickupId,
                string beforeStopId,
                long directMinutes,
                long toPickupMinutes,
                long fromPickupMinutes,
                long detourMinutes,
                long addedMinutes,
                long remainingReserveMinutes)
            {
                GapIndex = gapIndex;
                AfterStopId = afterStopId;
                PickupId = pickupId;
                BeforeStopId = beforeStopId;
                DirectMinutes = directMinutes;
                ToPickupMinutes = toPickupMinutes;
                FromPickupMinutes = fromPickupMinutes;
                DetourMinutes = detourMinutes;
                AddedMinutes = addedMinutes;
                RemainingReserveMinutes = remainingReserveMinutes;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly IReadOnlyList<CargoFit.Feature> MissingFeatures;
            public readonly Outcome? Decision;
            public readonly Insertion? Selected;

            internal Result(
                CargoFit.Verdict verdict,
                IReadOnlyList<CargoFit.Feature> missingFeatures,
                Outcome? decision,
                Insertion? selected)
            {
                Verdict = verdict;
                MissingFeatures = missingFeatures;
                Decision = decision;
                Selected = selected;
            }
        }

        private sealed class OrdinalPairComparer : IEqualityComparer<(string From, string To)>
        {
            public static readonly OrdinalPairComparer Instance = new OrdinalPairComparer();

            public bool Equals((string From, string To) x, (string From, string To) y) =>
                string.Equals(x.From, y.From, StringComparison.Ordinal) &&
                string.Equals(x.To, y.To, StringComparison.Ordinal);

            public int GetHashCode((string From, string To) obj)
            {
                unchecked
                {
                    int h1 = StringComparer.Ordinal.GetHashCode(obj.From);
                    int h2 = StringComparer.Ordinal.GetHashCode(obj.To);
                    return (h1 * 397) ^ h2;
                }
            }
        }

        private static bool IsValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && string.Equals(id, id.Trim(), StringComparison.Ordinal);

        /// <summary>
        /// Evaluates inserting <paramref name="pickupId"/> between adjacent stops of <paramref name="route"/>.
        /// Picks the smallest added drive time that fits within <paramref name="reserveMinutes"/>
        /// (<c>AddedMinutes &lt;= reserveMinutes</c>), breaking ties by the earliest gap index.
        /// Calls <see cref="CargoFit.Check"/> for <see cref="CargoFit.Feature.Pallets"/> before validation.
        /// Returns a verdict without a decision when CargoFit is Unknown or Incompatible.
        /// Does not mutate input collections.
        /// </summary>
        public static Result Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<string> route,
            string pickupId,
            IReadOnlyList<DriveTime> matrix,
            long reserveMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status, fit.Missing, null, null);

            if (route == null) throw new ArgumentNullException(nameof(route));
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            if (reserveMinutes < 0)
                throw new ArgumentOutOfRangeException(nameof(reserveMinutes), "Reserve minutes must be non-negative.");
            if (!IsValidId(pickupId))
                throw new ArgumentException("Pickup stop ID must be non-blank and trimmed.", nameof(pickupId));
            if (route.Count < 2)
                throw new ArgumentException("Route must contain at least two stops.", nameof(route));

            var knownStops = new HashSet<string>(StringComparer.Ordinal) { pickupId };
            var seenInRoute = new HashSet<string>(StringComparer.Ordinal);
            int lastIndex = route.Count - 1;
            for (int i = 0; i <= lastIndex; i++)
            {
                string stopId = route[i];
                if (!IsValidId(stopId))
                    throw new ArgumentException("Route stop ID must be non-blank and trimmed.", nameof(route));
                if (string.Equals(stopId, pickupId, StringComparison.Ordinal))
                    throw new ArgumentException("Pickup stop ID must not already appear on the route.", nameof(pickupId));

                // Allow a closed round-trip back to the starting stop when route has at least 3 entries.
                bool isClosingReturn = i == lastIndex && route.Count >= 3 &&
                    string.Equals(stopId, route[0], StringComparison.Ordinal);
                if (!isClosingReturn && !seenInRoute.Add(stopId))
                    throw new ArgumentException("Route contains a duplicate stop ID.", nameof(route));

                knownStops.Add(stopId);
            }

            var travel = new Dictionary<(string From, string To), long>(matrix.Count, OrdinalPairComparer.Instance);
            for (int i = 0; i < matrix.Count; i++)
            {
                DriveTime entry = matrix[i];
                if (!IsValidId(entry.From) || !IsValidId(entry.To))
                    throw new ArgumentException("Matrix stop IDs must be non-blank and trimmed.", nameof(matrix));
                if (!knownStops.Contains(entry.From) || !knownStops.Contains(entry.To))
                    throw new ArgumentException("Matrix references an unknown stop ID.", nameof(matrix));
                if (entry.Minutes < 0)
                    throw new ArgumentException("Matrix drive time must be non-negative.", nameof(matrix));
                if (string.Equals(entry.From, entry.To, StringComparison.Ordinal) && entry.Minutes != 0)
                    throw new ArgumentException("Self-loop drive time must be zero.", nameof(matrix));

                var key = (entry.From, entry.To);
                if (travel.ContainsKey(key))
                    throw new ArgumentException("Matrix contains a duplicate directed pair.", nameof(matrix));
                travel.Add(key, entry.Minutes);
            }

            Insertion? best = null;
            checked
            {
                for (int i = 0; i < lastIndex; i++)
                {
                    string from = route[i];
                    string to = route[i + 1];

                    if (!travel.TryGetValue((from, to), out long direct))
                        throw new ArgumentException("Matrix is missing direct drive time for a route leg.", nameof(matrix));
                    if (!travel.TryGetValue((from, pickupId), out long toPickup))
                        throw new ArgumentException("Matrix is missing drive time to pickup stop.", nameof(matrix));
                    if (!travel.TryGetValue((pickupId, to), out long fromPickup))
                        throw new ArgumentException("Matrix is missing drive time from pickup stop.", nameof(matrix));

                    long detour = toPickup + fromPickup;
                    long added = detour - direct;

                    if (added <= reserveMinutes)
                    {
                        long remaining = reserveMinutes - added;
                        if (!best.HasValue || added < best.Value.AddedMinutes)
                        {
                            best = new Insertion(
                                i,
                                from,
                                pickupId,
                                to,
                                direct,
                                toPickup,
                                fromPickup,
                                detour,
                                added,
                                remaining);
                        }
                    }
                }
            }

            return best.HasValue
                ? new Result(fit.Status, fit.Missing, Outcome.Inserted, best)
                : new Result(fit.Status, fit.Missing, Outcome.Refused, null);
        }
    }
}
