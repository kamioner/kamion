using System;

namespace Game.Controls
{
    /// <summary>One instance per driving session. Pause requests affect only the wheel pause reason.</summary>
    public sealed class Wave27ReconnectGate
    {
        public enum Phase { Inactive, Driving, Disconnected, AwaitingConfirmation }
        public enum PauseRequest { None, Acquire, Release }

        public Phase State { get; private set; }

        readonly Action stopFfb;

        public Wave27ReconnectGate(Action stopFfb)
        {
            this.stopFfb = stopFfb ?? throw new ArgumentNullException(nameof(stopFfb));
        }

        // wheelSelected is the player's chosen input, independent of device availability.
        // confirmPressed is a fresh press, never a held level. Tick also while paused.
        public PauseRequest Tick(bool wheelSelected, bool connected, bool confirmPressed,
            bool pausedElsewhere, ref DriverIntent intent)
        {
            var request = PauseRequest.None;
            bool waiting = State == Phase.Disconnected || State == Phase.AwaitingConfirmation;
            if (!wheelSelected)
            {
                State = Phase.Inactive;
                if (waiting) request = PauseRequest.Release;
            }
            else if (!connected)
            {
                intent = default;
                if (State == Phase.Inactive || State == Phase.Disconnected)
                    return PauseRequest.None;

                State = Phase.Disconnected;
                stopFfb();
                return waiting ? PauseRequest.None : PauseRequest.Acquire;
            }
            else if (State == Phase.Disconnected)
            {
                State = Phase.AwaitingConfirmation;
            }
            else if (State == Phase.AwaitingConfirmation && !confirmPressed)
            {
                intent = default;
                return PauseRequest.None;
            }
            else
            {
                State = Phase.Driving;
                if (waiting) request = PauseRequest.Release;
            }

            if (pausedElsewhere || State == Phase.AwaitingConfirmation)
                intent = default;
            return request;
        }
    }
}
