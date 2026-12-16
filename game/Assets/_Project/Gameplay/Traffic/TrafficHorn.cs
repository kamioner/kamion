using System;
using Game.Core;

namespace Game.Gameplay.Traffic
{
    /// <summary>One instance per driver. Sample once per active simulation tick.</summary>
    public sealed class TrafficHorn
    {
        readonly Func<bool> reassessThreat;
        readonly int quietTicks;
        int clearTicks;
        bool playerHeld;

        // Bind a read-only sensor once. Priority and reservations stay with the session.
        public TrafficHorn(int quietTicks, Func<bool> reassessThreat)
        {
            if (quietTicks < 1) throw new ArgumentOutOfRangeException(nameof(quietTicks));
            this.reassessThreat = reassessThreat ?? throw new ArgumentNullException(nameof(reassessThreat));
            this.quietTicks = clearTicks = quietTicks;
        }

        /// <returns>True only on the tick when this driver should sound a warning.</returns>
        public bool Step(bool immediateThreat)
        {
            bool held = AudioCues.AnyHornHeld;
            if (held && !playerHeld)
                immediateThreat |= reassessThreat();
            playerHeld = held;

            if (!immediateThreat)
            {
                if (clearTicks < quietTicks) clearTicks++;
                return false;
            }

            bool warn = clearTicks == quietTicks;
            clearTicks = 0;
            return warn;
        }
    }
}
