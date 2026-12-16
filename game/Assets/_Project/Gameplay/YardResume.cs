using System;
using Game.Core;

namespace Game.Gameplay
{
    public static class YardResume
    {
        public enum Result { NoMatch, Continue, Completed }

        // Inclusive bounds in the same east/north coordinates as the checkpoint.
        // Only Continue returns objects suitable for binding to the active session.
        public static Result Restore(string profileDirectory, string regionId,
            double west, double south, double east, double north,
            out DriveCheckpoint checkpoint, out DeliveryFlow flow)
        {
            checkpoint = null;
            flow = null;
            if (string.IsNullOrWhiteSpace(profileDirectory) || string.IsNullOrWhiteSpace(regionId) ||
                !(west < east && south < north) ||
                double.IsInfinity(west) || double.IsInfinity(south) ||
                double.IsInfinity(east) || double.IsInfinity(north))
                return Result.NoMatch;

            var recovery = new DeliveryRecovery(profileDirectory);
            if (recovery.Restore(out var point, out var trip) != SaveVersionGate.Result.Allowed ||
                !string.Equals(point.regionId, regionId, StringComparison.Ordinal))
                return Result.NoMatch;

            var tractor = point.tractor;
            if (!(west <= tractor.east && tractor.east <= east &&
                  south <= tractor.north && tractor.north <= north))
                return Result.NoMatch;

            if (trip.Current == DeliveryFlow.Stage.Unloaded) return Result.Completed;

            checkpoint = point;
            flow = trip;
            return Result.Continue;
        }
    }
}
