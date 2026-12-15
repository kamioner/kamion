using System;
using Event = Game.Gameplay.DeliveryFlow.Event;
using Stage = Game.Gameplay.DeliveryFlow.Stage;

namespace Game.Gameplay
{
    public static class DockRetry
    {
        public enum Result { Rejected, ApproachBlocked, ConditionsLost, DockReached, Unloaded }

        /// <summary>Pass the same accepted flow and fresh measurements for each explicit action.</summary>
        public static Result Apply(DeliveryFlow flow, Guid deliveryId, long sequence, Event action,
            bool dockMatches, DockEnvelope.Footprint dock, DockEnvelope.Footprint trailer,
            double tolerance, bool stopped, bool parkingBrakeEngaged, out UnloadGate.Result gate)
        {
            gate = UnloadGate.Evaluate(dockMatches, DockEnvelope.Fits(dock, trailer, tolerance),
                stopped, parkingBrakeEngaged);

            bool arriving = action == Event.DockReached && flow.Current == Stage.Driving;
            bool confirming = action == Event.UnloadConfirmed && flow.Current == Stage.AtDock;
            if (deliveryId != flow.DeliveryId || (!arriving && !confirming))
                return Result.Rejected;

            if (gate != UnloadGate.Result.Ready)
                return arriving ? Result.ApproachBlocked : Result.ConditionsLost;

            if (!flow.TryApply(deliveryId, sequence, action))
                return Result.Rejected;

            return arriving ? Result.DockReached : Result.Unloaded;
        }
    }
}
