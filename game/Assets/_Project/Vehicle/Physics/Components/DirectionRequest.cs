using System;

namespace Game.Vehicle.Physics
{
    public enum DirectionRejection { None, SpeedLimit, InvalidSpeed }

    /// <summary>Filter before latching the selector. Pass an edge from the controls layer,
    /// not a held button. A null command leaves the current selector untouched.</summary>
    public readonly struct DirectionRequest
    {
        public readonly GearSelector? Command;
        public readonly DirectionRejection Rejection;

        DirectionRequest(GearSelector? command, DirectionRejection rejection)
        {
            Command = command;
            Rejection = rejection;
        }

        public static DirectionRequest Evaluate(GearSelector current, GearSelector requested,
            bool pressedThisFrame, double speedMps, double limitMps)
        {
            if (!pressedThisFrame || current == requested) return default;
            if (requested == GearSelector.Neutral)
                return new DirectionRequest(requested, DirectionRejection.None);

            // Match AmtController's strict comparison, including changes from N.
            if (!(limitMps > 0) || double.IsInfinity(limitMps) ||
                double.IsNaN(speedMps) || double.IsInfinity(speedMps))
                return new DirectionRequest(null, DirectionRejection.InvalidSpeed);
            if (Math.Abs(speedMps) >= limitMps)
                return new DirectionRequest(null, DirectionRejection.SpeedLimit);

            return new DirectionRequest(requested, DirectionRejection.None);
        }
    }
}
