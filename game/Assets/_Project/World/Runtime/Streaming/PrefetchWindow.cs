namespace Game.World.Streaming
{
    public static class PrefetchWindow
    {
        public enum Decision { Unknown, Stopped, Wait, StartNow }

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
