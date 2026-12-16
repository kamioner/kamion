using System;

namespace Game.Core
{
    /// <summary>Local road wetness. Durations cover the entire dry-to-wet or wet-to-dry range.</summary>
    public sealed class RainTransition
    {
        readonly double wettingSeconds;
        readonly double dryingSeconds;
        // Keep sub-float increments between simulation steps.
        double wetness;

        public float Wetness => (float)wetness;

        public RainTransition(double wettingSeconds, double dryingSeconds, float initialWetness = 0f)
        {
            if (!(wettingSeconds > 0) || double.IsInfinity(wettingSeconds))
                throw new ArgumentOutOfRangeException(nameof(wettingSeconds));
            if (!(dryingSeconds > 0) || double.IsInfinity(dryingSeconds))
                throw new ArgumentOutOfRangeException(nameof(dryingSeconds));

            this.wettingSeconds = wettingSeconds;
            this.dryingSeconds = dryingSeconds;
            wetness = float.IsNaN(initialWetness) ? 0 : Math.Clamp(initialWetness, 0f, 1f);
        }

        /// <summary>In-memory copy of the simulation clocks. All instance fields are value types.</summary>
        public sealed class Snapshot
        {
            readonly RainTransition state;

            internal Snapshot(RainTransition source) => state = source.Copy();

            public RainTransition Restore() => state.Copy();
        }

        RainTransition Copy() => (RainTransition)MemberwiseClone();

        public Snapshot CaptureSnapshot() => new Snapshot(this);

        /// <summary>Pass zero simulation seconds when paused. Invalid deltas leave the state intact.</summary>
        public float Advance(bool raining, double simulationDeltaSeconds)
        {
            if (simulationDeltaSeconds > 0 && !double.IsInfinity(simulationDeltaSeconds))
            {
                wetness = raining
                    ? Math.Min(1, wetness + simulationDeltaSeconds / wettingSeconds)
                    : Math.Max(0, wetness - simulationDeltaSeconds / dryingSeconds);
            }
            return Wetness;
        }
    }
}
