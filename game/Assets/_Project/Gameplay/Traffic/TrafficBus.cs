using System;
using Agent = Game.Gameplay.Traffic.FollowingController.Agent;

namespace Game.Gameplay.Traffic
{
    // One directed route per leg, with a stop at its destination.
    public sealed class TrafficBus
    {
        public enum Phase { Driving, Requested, Entering, Dwelling, WaitingForGap, Returning }

        public readonly struct Stop
        {
            public readonly TrafficRoute Leg;
            public readonly TrafficBay Bay;
            public readonly int DwellTicks;

            public Stop(TrafficRoute leg, TrafficBay bay, int dwellTicks)
            {
                if (leg == null || leg.Directed.Count == 0) throw new ArgumentException(nameof(leg));
                Bay = bay ?? throw new ArgumentNullException(nameof(bay));
                if (dwellTicks <= 0) throw new ArgumentOutOfRangeException(nameof(dwellTicks));
                Leg = leg;
                DwellTicks = dwellTicks;
            }
        }

        readonly Agent driver;
        readonly Stop[] stops;
        long parkedAt;
        public Phase State { get; private set; }
        public int NextIndex { get; private set; }
        public Stop Next => stops[NextIndex];
        public int Served { get; private set; }
        public int Skipped { get; private set; }
        public int LastSkippedIndex { get; private set; } = -1;

        public TrafficBus(Agent driver, params Stop[] loop)
        {
            if (driver == null || driver.Length != TrafficProfiles.RegionalBus.Length)
                throw new ArgumentException(nameof(driver));
            if (loop == null || loop.Length == 0) throw new ArgumentException(nameof(loop));
            foreach (var stop in loop)
                if (stop.Leg == null) throw new ArgumentException(nameof(loop));
            this.driver = driver;
            stops = (Stop[])loop.Clone();
        }

        // Collect on crossing the final directed edge. The session calls
        // TrafficBay.Resolve once per bay with all requests before ApplyGrant.
        public bool TryRequest(TrafficRoute leg, int edgeIndex, out (Agent agent, double width) request)
        {
            request = default;
            if (State != Phase.Driving || leg != Next.Leg || edgeIndex != leg.Directed.Count - 1)
                return false;
            driver.WantsExit = true;
            request = (driver, TrafficProfiles.RegionalBus.Width);
            State = Phase.Requested;
            return true;
        }

        public void ApplyGrant()
        {
            if (State != Phase.Requested) return;
            if (Next.Bay.Owner == driver)
            {
                State = Phase.Entering;
                return;
            }
            driver.WantsExit = false;
            LastSkippedIndex = NextIndex;
            Skipped++;
            Advance();
        }

        public bool Park(long tick)
        {
            if (State != Phase.Entering || !Next.Bay.Enter(driver)) return false;
            parkedAt = tick;
            State = Phase.Dwelling;
            return true;
        }

        // Use the simulation clock. Gap approval starts the manoeuvre,
        // but the bay remains occupied until the rear clears it.
        public void Step(long tick, bool gapClear)
        {
            if (State == Phase.Dwelling && tick - parkedAt >= Next.DwellTicks)
                State = Phase.WaitingForGap;
            if (State == Phase.WaitingForGap && gapClear)
                State = Phase.Returning;
        }

        public bool RearCleared()
        {
            if (State != Phase.Returning || !Next.Bay.Exit(driver)) return false;
            Served++;
            Advance();
            return true;
        }

        void Advance()
        {
            NextIndex = (NextIndex + 1) % stops.Length;
            State = Phase.Driving;
        }
    }
}
