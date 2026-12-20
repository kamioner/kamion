namespace Game.Gameplay
{
    /// <summary>One synthetic lab connector. Step the queue from front to back.</summary>
    public sealed class SignalExit
    {
        public enum Phase { Unknown, Off, Red, Yellow, Green }
        public enum State { Waiting, Crossing, Cleared }
        public enum Decision { HoldUnknown, HoldSignal, HoldQueue, Enter, Continue, Leave, Done }

        // WORKING_VALUE: closed exit buffer in metres, docs/traffic/B-187.md.
        const float BufferStart = 10f;
        const float BufferEnd = 20f;

        Approach occupant;

        /// <summary>One vehicle for one traversal. Supply only current observations, null if missing.</summary>
        public sealed class Approach
        {
            readonly SignalExit connector;
            public State Status { get; private set; }

            public Approach(SignalExit connector)
            {
                this.connector = connector ?? throw new System.ArgumentNullException(nameof(connector));
            }

            public Decision Step(Phase phase, bool pathReady, float? playerRear, float? playerFront,
                bool rearPastConnector = false)
            {
                if (Status == State.Cleared)
                    return Decision.Done;

                if (Status == State.Crossing)
                {
                    if (!rearPastConnector)
                        return Decision.Continue;

                    connector.occupant = null;
                    Status = State.Cleared;
                    return Decision.Leave;
                }

                if (!pathReady || !playerRear.HasValue || !playerFront.HasValue ||
                    !float.IsFinite(playerRear.Value) || !float.IsFinite(playerFront.Value) ||
                    playerRear > playerFront)
                    return Decision.HoldUnknown;

                if (phase == Phase.Red || phase == Phase.Yellow)
                    return Decision.HoldSignal;
                if (phase != Phase.Green)
                    return Decision.HoldUnknown;

                if (connector.occupant != null || (playerRear <= BufferEnd && playerFront >= BufferStart))
                    return Decision.HoldQueue;

                connector.occupant = this;
                Status = State.Crossing;
                return Decision.Enter;
            }
        }
    }
}
