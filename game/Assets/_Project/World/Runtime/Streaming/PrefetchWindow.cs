namespace Game.World.Streaming
{
    public static class PrefetchWindow
    {
        public enum Decision { Unknown, Stopped, Wait, StartNow }

        // A complete observation may advance the configured start, never delay it.
        public static Decision Evaluate(double routeMeters, double speedMps,
            long? loadMs, long? activationMs, long safetyMs, LoadPhaseTrace trace,
            string direction, string target, string tier)
        {
            if (trace != null && trace.TryGetTiming(direction, target, tier, out var timing) &&
                !(loadMs < 0 || activationMs < 0) &&
                (!loadMs.HasValue || !activationMs.HasValue ||
                 timing.load + timing.activation > (double)loadMs.Value + activationMs.Value))
                return Evaluate(routeMeters, speedMps, timing.load, timing.activation, safetyMs);

            return Evaluate(routeMeters, speedMps, loadMs, activationMs, safetyMs);
        }

        // Remaining distance follows the selected route up to the seam.
        public static Decision Evaluate(double routeMeters, double speedMps,
            long? loadMs, long? activationMs, long safetyMs)
        {
            if (!loadMs.HasValue || !activationMs.HasValue ||
                loadMs < 0 || activationMs < 0 || safetyMs < 0 ||
                !(routeMeters >= 0) || double.IsInfinity(routeMeters) ||
                !(speedMps >= 0) || double.IsInfinity(speedMps))
                return Decision.Unknown;
            if (speedMps == 0) return Decision.Stopped;

            double windowMs = (double)loadMs.Value + activationMs.Value + safetyMs;
            // Compare ETA <= window in scaled units, without rounding to whole ms.
            return routeMeters * 1000 <= speedMps * windowMs
                ? Decision.StartNow : Decision.Wait;
        }
    }
}
