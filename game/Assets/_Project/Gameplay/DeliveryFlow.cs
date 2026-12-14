using System;

namespace Game.Gameplay
{
    /// <summary>One instance per acceptance. Use the GUID returned by DeliveryLedger.Accept.</summary>
    public sealed class DeliveryFlow
    {
        public enum Stage { AwaitingCoupling, Driving, AtDock, Unloaded }
        public enum Event { Coupled, Detached, DockReached, UnloadConfirmed }

        public Guid DeliveryId { get; }
        public string DefinitionId { get; }
        public Stage Current { get; private set; } = Stage.AwaitingCoupling;
        long lastSequence = -1;

        public DeliveryFlow(Guid deliveryId, string definitionId)
        {
            if (deliveryId == Guid.Empty) throw new ArgumentException("Missing delivery ID.", nameof(deliveryId));
            if (string.IsNullOrWhiteSpace(definitionId))
                throw new ArgumentException("Missing definition ID.", nameof(definitionId));

            DeliveryId = deliveryId;
            DefinitionId = definitionId;
        }

        /// <summary>
        /// Supply events in increasing sequence order starting at zero or higher.
        /// Retries keep their original sequence. Returns true only for a stage change.
        /// </summary>
        public bool TryApply(Guid deliveryId, long sequence, Event action)
        {
            if (deliveryId != DeliveryId || sequence <= lastSequence || Current == Stage.Unloaded)
                return false;

            // Consume even premature observations so replay cannot unlock a later stage.
            lastSequence = sequence;
            switch (action)
            {
                case Event.Coupled when Current == Stage.AwaitingCoupling:
                    Current = Stage.Driving;
                    return true;
                case Event.Detached when Current == Stage.Driving || Current == Stage.AtDock:
                    Current = Stage.AwaitingCoupling;
                    return true;
                case Event.DockReached when Current == Stage.Driving:
                    Current = Stage.AtDock;
                    return true;
                case Event.UnloadConfirmed when Current == Stage.AtDock:
                    Current = Stage.Unloaded;
                    return true;
                default:
                    return false;
            }
        }
    }
}
