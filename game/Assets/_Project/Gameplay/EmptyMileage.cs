using System;

namespace Game.Gameplay
{
    /// <summary>One ordered odometer stream. Record the start, every cargo change and the end.</summary>
    public sealed class EmptyMileage
    {
        public double EmptyKm { get; private set; }
        public double LoadedKm { get; private set; }
        public double UnresolvedKm { get; private set; }
        public int GapCount { get; private set; }

        double? previousKm;
        bool wasLoaded;

        /// <summary>
        /// The cargo state applies from this reading onward. A rollback starts a new
        /// baseline without attributing any distance across the gap.
        /// </summary>
        public void Record(double odometerKm, bool loadedAfter) =>
            Record(odometerKm, loadedAfter, changedBetweenReadings: false);

        /// <summary>Flag any unmeasured cargo transition inside the preceding interval.
        /// Its entire distance remains unresolved, even if the final state repeats.</summary>
        public void Record(double odometerKm, bool loadedAfter, bool changedBetweenReadings)
        {
            if (odometerKm < 0 || double.IsNaN(odometerKm) || double.IsInfinity(odometerKm))
                throw new ArgumentOutOfRangeException(nameof(odometerKm));

            if (previousKm.HasValue)
            {
                double delta = odometerKm - previousKm.Value;
                if (delta < 0) GapCount++;
                else if (changedBetweenReadings) UnresolvedKm += delta;
                else if (wasLoaded) LoadedKm += delta;
                else EmptyKm += delta;
            }

            previousKm = odometerKm;
            wasLoaded = loadedAfter;
        }
    }
}
