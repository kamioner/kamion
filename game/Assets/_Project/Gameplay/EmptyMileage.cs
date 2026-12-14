using System;

namespace Game.Gameplay
{
    /// <summary>One ordered odometer stream. Record the start, every cargo change and the end.</summary>
    public sealed class EmptyMileage
    {
        public double EmptyKm { get; private set; }
        public double LoadedKm { get; private set; }
        public int GapCount { get; private set; }

        double? previousKm;
        bool wasLoaded;

        /// <summary>
        /// The cargo state applies from this reading onward. A rollback starts a new
        /// baseline without attributing any distance across the gap.
        /// </summary>
        public void Record(double odometerKm, bool loadedAfter)
        {
            if (odometerKm < 0 || double.IsNaN(odometerKm) || double.IsInfinity(odometerKm))
                throw new ArgumentOutOfRangeException(nameof(odometerKm));

            if (previousKm.HasValue)
            {
                double delta = odometerKm - previousKm.Value;
                if (delta < 0) GapCount++;
                else if (wasLoaded) LoadedKm += delta;
                else EmptyKm += delta;
            }

            previousKm = odometerKm;
            wasLoaded = loadedAfter;
        }
    }
}
