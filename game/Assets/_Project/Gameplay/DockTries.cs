using System;

namespace Game.Gameplay
{
    /// <summary>
    /// Tries of one docking manoeuvre: when to remember the place to return to, what counts as a try, and which way out is
    /// open. Pure: it never moves the combination (<see cref="DockManoeuvre"/> does).
    /// </summary>
    public sealed class DockTries
    {
        // WORKING_VALUE. A short pull forward is a normal correction. A long one starts the manoeuvre again.
        public const double StartedM = 2, PullOutM = 12;
        public const int HandOverAfter = 2;
        // Backing up by less than this keeps the return point fresh (rolling back, a short nudge).
        public const double KeepM = 0.3;

        double back, forward;
        bool taken;

        /// <summary>The player backed up from the remembered place. It stays the same until the next delivery.</summary>
        public bool Frozen { get; private set; }
        public int Failed { get; private set; }
        /// <summary>The yard driver parked the combination: no result of the manoeuvre.</summary>
        public bool HandedOver { get; private set; }
        public double BackedM => back;
        public bool Trying => back >= StartedM;
        /// <summary>1 = the first try.</summary>
        public int Current => Failed + 1;

        /// <summary>Offered once a try has really begun. Before that there is nothing to repeat.</summary>
        public bool CanRetry => Frozen && !HandedOver && (Trying || Failed > 0);
        public bool CanHandOver => CanRetry && Failed >= HandOverAfter;

        public void Reset()
        {
            back = forward = 0;
            Failed = 0;
            Frozen = HandedOver = taken = false;
        }

        /// <summary>One frame of the manoeuvre. Returns true when the pose of this frame is the place to return to.</summary>
        /// <param name="metres">Driven in this frame, negative = backwards.</param>
        /// <param name="atStart">Standing in the drawn starting place, or the course has none.</param>
        /// <param name="parked">The trailer is in the dock and stopped.</param>
        public bool Tick(double metres, bool atStart, bool parked)
        {
            if (parked || HandedOver || double.IsNaN(metres)) return false;
            if (metres < 0)
            {
                back -= metres;
                forward = 0;
                if (back >= KeepM && taken) Frozen = true;
            }
            else
            {
                forward += metres;
                if (Trying && forward >= PullOutM) EndTry();
                else if (!Trying && forward >= KeepM) back = 0;
            }
            if (Frozen || !atStart || back > 0) return false;
            return taken = true;
        }

        /// <summary>The course gives the place itself (game loaded in the middle of the manoeuvre, start place skipped).</summary>
        public void UseGivenPlace()
        {
            taken = Frozen = true;
        }

        /// <summary>After the combination was put back. A try that had begun counts as failed.</summary>
        public void Returned()
        {
            if (!CanRetry) throw new InvalidOperationException();
            if (Trying) EndTry();
            back = forward = 0;
        }

        /// <summary>After the combination was put into the dock.</summary>
        public void GivenAway()
        {
            if (!CanHandOver) throw new InvalidOperationException();
            HandedOver = true;
        }

        void EndTry()
        {
            Failed++;
            back = forward = 0;
        }
    }
}
