using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BreakEvenSequence
    {
        public enum Status { NotReached, Recovered, Uncertain, NoInitialLoss }

        /// <summary>
        /// Supply trips in chronological order for one profile and shift.
        /// TripNumber is one-based and present only for the first recovery.
        /// </summary>
        public static (Status State, int? TripNumber) Evaluate(
            decimal openingPln, IReadOnlyList<TripNetSummary> trips)
        {
            if (trips == null) throw new ArgumentNullException(nameof(trips));
            if (openingPln >= 0m) return (Status.NoInitialLoss, null);

            decimal balance = openingPln;
            for (int i = 0; i < trips.Count; i++)
            {
                decimal? profit = trips[i]?.Profit;
                if (!profit.HasValue) return (Status.Uncertain, null);

                balance += profit.Value;
                if (balance >= 0m) return (Status.Recovered, i + 1);
            }
            return (Status.NotReached, null);
        }
    }
}
