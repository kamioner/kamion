namespace Game.Gameplay
{
    public static class UnloadGate
    {
        public enum Result
        {
            WrongDock,
            OutsideEnvelope,
            Moving,
            ParkingBrakeReleased,
            Ready
        }

        // Report the first unmet condition in maneuver order. Only Ready permits confirmation.
        public static Result Evaluate(bool dockMatches, bool insideEnvelope, bool stopped, bool parkingBrakeEngaged)
        {
            if (!dockMatches) return Result.WrongDock;
            if (!insideEnvelope) return Result.OutsideEnvelope;
            if (!stopped) return Result.Moving;
            if (!parkingBrakeEngaged) return Result.ParkingBrakeReleased;
            return Result.Ready;
        }
    }
}
