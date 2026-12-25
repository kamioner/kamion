namespace Game.Gameplay
{
    /// <summary>Presentation only. A receipt loaded from disk goes straight to the payout card.</summary>
    public static class DockSequence
    {
        public enum Shot { Ramp, Trail, Payout }
        public const double RampSeconds = 3.5, TrailSeconds = 5; // WORKING_VALUE

        public static Shot At(double elapsed, bool skip, bool hasTrail)
        {
            if (skip) return Shot.Payout;
            if (elapsed < RampSeconds) return Shot.Ramp;
            return hasTrail && elapsed < RampSeconds + TrailSeconds ? Shot.Trail : Shot.Payout;
        }
    }
}
