namespace Game.Core.Navigation
{
    /// <summary>Gate ETA in seconds for the same route with and without the Knyszyn stop.</summary>
    public readonly struct SkippedStopEta
    {
        public readonly float PlannedSeconds;
        public readonly float SkippedSeconds;

        SkippedStopEta(float plannedSeconds, float skippedSeconds)
        {
            PlannedSeconds = plannedSeconds;
            SkippedSeconds = skippedSeconds;
        }

        /// <summary>Positions are metres along the route. Invalid inputs yield no estimate.</summary>
        public static SkippedStopEta? Calculate(RoutePath route, float currentS, float gateS,
            float stopS, float stopSeconds)
        {
            float? drive = NavEta.SecondsBetween(route, currentS, gateS);
            if (!drive.HasValue || !(0f <= stopS && stopS <= route.Length) ||
                float.IsInfinity(stopS) || !(stopSeconds >= 0f) || float.IsInfinity(stopSeconds))
                return null;

            float planned = drive.Value;
            if (currentS <= stopS && stopS < gateS)
                planned += stopSeconds;

            if (float.IsNaN(planned) || float.IsInfinity(planned))
                return null;

            return new SkippedStopEta(planned, drive.Value);
        }
    }
}
