using System;
using System.Collections.Generic;
using Game.UI.Navigation;

namespace Game.Gameplay
{
    /// <summary>
    /// From "Biorę" on the payout screen to an accepted course. The offer rules stay in NavStreamFollower: the rig has to
    /// stand still at the pickup, then the offers are scanned and the chosen one is requested. No Unity calls here.
    /// </summary>
    public sealed class NextCourse
    {
        public enum Step { None, Offered, Drive, Stop, Checking, Refused, Accepted }
        public enum Command { None, Scan, Request, CancelScan }

        // WORKING_VALUE: standing still long enough for the suspension to settle (offer scan tolerance is 2 cm).
        public const float StillMs = 0.05f, StillSeconds = 1f, MovedMs = 0.5f;
        /// <summary>WORKING_VALUE: a pickup further away is not "next door".</summary>
        public const double NearbyM = 1000;

        public Step Current { get; private set; }
        public string Id { get; private set; }
        public bool FromMemory { get; private set; }
        float still;
        bool requested;

        public void Offer(string id)
        {
            Reset();
            if (string.IsNullOrWhiteSpace(id)) return;
            Id = id;
            Current = Step.Offered;
        }

        public bool Take(bool fromMemory = false)
        {
            if (Current != Step.Offered && Current != Step.Refused) return false;
            // A retry after a refused scan keeps the driver's original choice.
            if (Current == Step.Offered) FromMemory = fromMemory;
            Current = Step.Drive;
            still = 0;
            requested = false;
            return true;
        }

        /// <summary>Drops a running check. The rig has to stand still again before the next one.</summary>
        public void Interrupt()
        {
            if (Current != Step.Checking && Current != Step.Stop) return;
            Current = Step.Drive;
            still = 0;
            requested = false;
        }

        public void Reset()
        {
            Id = null;
            FromMemory = false;
            Current = Step.None;
            still = 0;
            requested = false;
        }

        /// <param name="toEdgeM">Metres to the edge of the pickup area, zero or less inside it.</param>
        /// <param name="listed">The scan has offered <see cref="Id"/>.</param>
        /// <param name="activeId">Definition ID of the open delivery, or null.</param>
        public Command Tick(double toEdgeM, float speedMs, float dt, bool scanning, bool listed, string activeId)
        {
            if (Current == Step.None || Current == Step.Offered || Current == Step.Accepted) return Command.None;
            if (!string.IsNullOrEmpty(activeId))
            {
                Current = Step.Accepted;
                return Command.None;
            }
            float speed = Math.Abs(speedMs);
            bool inside = toEdgeM <= 0;
            if (Current == Step.Refused)
            {
                // Another attempt from the same place would give the same answer.
                if (speed > MovedMs) Take();
                return Command.None;
            }
            if (Current == Step.Checking)
            {
                if (!inside || speed > StillMs)
                {
                    Current = Step.Drive;
                    still = 0;
                    requested = false;
                    return Command.CancelScan;
                }
                // The request is synchronous: without an open delivery on the next tick it was refused.
                if (!requested && listed)
                {
                    requested = true;
                    return Command.Request;
                }
                if (requested || !scanning)
                {
                    Current = Step.Refused;
                    return Command.CancelScan;
                }
                return Command.None;
            }
            Current = inside ? Step.Stop : Step.Drive;
            still = inside && speed <= StillMs ? still + dt : 0;
            if (still < StillSeconds) return Command.None;
            Current = Step.Checking;
            requested = false;
            return Command.Scan;
        }

        /// <summary>The nearest pickup. At the same place an offer for a regular client comes first, then the better pay.</summary>
        public static NavTripData Pick(IEnumerable<NavTripData> open, double x, double y, out double metres)
        {
            NavTripData best = null;
            metres = NearbyM;
            foreach (var trip in open)
            {
                double dx = trip.pickupX - x, dy = trip.pickupY - y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance > NearbyM) continue;
                if (best != null)
                {
                    // WORKING_VALUE: pickups within a metre are the same place.
                    if (distance > metres + 1) continue;
                    if (distance >= metres - 1 && (best.regular && !trip.regular ||
                        best.regular == trip.regular && trip.agreedGrosz <= best.agreedGrosz)) continue;
                }
                best = trip;
                metres = distance;
            }
            return best;
        }

        /// <summary>True when <paramref name="next"/> goes back over the tiles of <paramref name="done"/>.</summary>
        public static bool IsWayBack(NavTripData done, NavTripData next)
        {
            if (done?.tiles == null || next?.tiles == null || done.tiles.Length != next.tiles.Length) return false;
            for (int i = 0; i < done.tiles.Length; i++)
                if (done.tiles[i] != next.tiles[next.tiles.Length - 1 - i]) return false;
            return done.tiles.Length > 0;
        }
    }
}
