using System.Collections.Generic;
using Game.Core.Navigation;
using Request = Game.Gameplay.Traffic.TrafficConflict.Request;
using Result = Game.Gameplay.Traffic.TrafficConflict.Result;

namespace Game.Gameplay.Traffic
{
    // One junction, one snapshot of queue heads per fixed step.
    public sealed class TrafficPriority
    {
        public enum Sign { Unknown, Equal, Main, Yield, Stop }
        public enum Inlet { North, East, South, West }
        public enum Decision { UnknownControl, MustStop, Blocked, Yield, Granted }

        // Keep for one vehicle's approach only. A stop remains valid while waiting for a gap.
        public sealed class Approach
        {
            public readonly Request Claim;
            public readonly Inlet From;
            public Sign Control;
            public bool SignalAllows = true;
            public Decision State { get; internal set; }
            bool stopped;

            public Approach(Request claim, Inlet from, Sign control)
            {
                Claim = claim;
                From = from;
                Control = control;
            }

            public void ObserveAtLine(float speed)
            {
                if (Control == Sign.Stop && speed == 0f) stopped = true;
            }

            internal bool Prepare()
            {
                Claim.Decision = Result.Invalid;
                State = Decision.UnknownControl;
                if ((uint)From > (uint)Inlet.West || Control <= Sign.Unknown || Control > Sign.Stop)
                    return false;
                State = Decision.MustStop;
                if (Control == Sign.Stop && !stopped) return false;
                State = Decision.Blocked;
                if (!SignalAllows || Claim.Path == null || !(Claim.Length > 0) ||
                    float.IsInfinity(Claim.Length) || !(Claim.FreeExit >= Claim.Length)) return false;
                State = Decision.Yield;
                return true;
            }
        }

        readonly TrafficConflict zones;
        readonly bool[,] waits;
        readonly List<Request> ready;

        public TrafficPriority(TrafficConflict zones, int capacity)
        {
            this.zones = zones;
            waits = new bool[capacity, capacity];
            ready = new List<Request>(capacity);
        }

        static int Rank(Sign sign) => sign == Sign.Main ? 2 : sign == Sign.Equal ? 1 : 0;

        static bool YieldsTo(Approach a, Approach b)
        {
            var x = a.Claim.Path;
            var y = b.Claim.Path;
            bool sharedExit = x.To.Level == y.To.Level && x.To.Directed == y.To.Directed &&
                x.To.Lane == y.To.Lane;
            if (!sharedExit && !x.ConflictsWith(y)) return false;
            if (Rank(a.Control) != Rank(b.Control)) return Rank(a.Control) < Rank(b.Control);
            // Clockwise inlet order. Looking inward from north, west is on the right.
            int delta = ((int)b.From - (int)a.From + 4) % 4;
            return delta == 3 || (delta == 2 && x.Turn == RouteGraph.LaneLeft &&
                (y.Turn == RouteGraph.LaneThrough || y.Turn == RouteGraph.LaneRight));
        }

        public void Resolve(params Approach[] heads)
        {
            int n = heads.Length;
            if (n > waits.GetLength(0)) throw new System.ArgumentOutOfRangeException(nameof(heads));
            ready.Clear();
            foreach (var head in heads) head.Prepare();
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    waits[i,j] = i != j && heads[i].State == Decision.Yield &&
                        heads[j].State == Decision.Yield && YieldsTo(heads[i], heads[j]);

            // Reachability distinguishes a closed cycle from vehicles queued behind it.
            for (int k = 0; k < n; k++)
                for (int i = 0; i < n; i++)
                    if (waits[i,k])
                        for (int j = 0; j < n; j++) waits[i,j] |= waits[k,j];

            Request winner = null;
            foreach (var head in heads) head.Claim.Priority = Rank(head.Control);
            for (int i = 0; i < n; i++)
            {
                if (heads[i].State != Decision.Yield) continue;
                bool external = false;
                for (int j = 0; j < n; j++)
                    if (waits[i,j] && !waits[j,i]) { external = true; break; }
                if (external) continue;
                var claim = heads[i].Claim;
                if (!waits[i,i]) ready.Add(claim);
                else if (winner == null || claim.CompareTo(winner) < 0) winner = claim;
            }
            if (ready.Count == 0 && zones.Active == 0 && winner != null) ready.Add(winner);
            zones.Resolve(ready);
            foreach (var head in heads)
                if (head.Claim.Decision == Result.Granted) head.State = Decision.Granted;
                else if (head.Claim.Decision == Result.Occupied) head.State = Decision.Blocked;
        }
    }
}
