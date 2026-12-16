using System;

namespace Game.World.Streaming
{
    /// <summary>One selected itinerary. Policy accounts for all residents, including
    /// proximity loads. Commitments additionally bound speculative reads only.</summary>
    public sealed class RoutePrefetch
    {
        readonly string[] visits;
        readonly RouteHorizon horizon;
        readonly RouteHorizon.Entry[] next = new RouteHorizon.Entry[1];
        readonly TileRetryGate retry;
        public LoadCommitments Commitments { get; }
        public long PlanRevision { get; set; }
        public (long revision, int visit, double meters, string tileId)? FirstRequest { get; private set; }
        int sampleVisit = -1;
        double progress, speed;
        long? load, activation;
        long safety;

        public RoutePrefetch(string[] route, double[] legMeters, LoadCommitments commitments, TileRetryGate gate)
        {
            horizon = new RouteHorizon(route, legMeters);
            visits = (string[])route.Clone();
            Commitments = commitments ?? throw new ArgumentNullException(nameof(commitments));
            retry = gate ?? throw new ArgumentNullException(nameof(gate));
        }

        internal void Install(WorldStreamer streamer) => streamer.FollowLap(visits);

        /// <summary>Navigation supplies distance travelled along this leg since entry,
        /// forward speed and the next tile's cost. A stale visit cannot trigger another leg.</summary>
        public void UpdateProgress(int visit, double meters, double speedMps,
            long? loadMs, long? activationMs, long safetyMs)
        {
            sampleVisit = visit;
            progress = meters;
            speed = speedMps;
            load = loadMs;
            activation = activationMs;
            safety = safetyMs;
        }

        internal bool Due(int visit, string id)
        {
            if (visit < 0 || visit != sampleVisit || !(progress >= 0) ||
                horizon.Scan(visit, double.MaxValue, next) == 0 || next[0].TileId != id) return false;
            return PrefetchWindow.Evaluate(next[0].DistanceMeters - progress, speed, load, activation, safety)
                == PrefetchWindow.Decision.StartNow;
        }

        internal bool Begin(string id, string tier, float memoryMB, out LoadCommitments.Read read)
        {
            read = null;
            double bytes = Math.Ceiling(memoryMB * 1048576d);
            if (!(bytes > 0 && bytes < long.MaxValue) ||
                !Commitments.TryReserve(id, tier, (long)bytes, out read)) return false;
            if (retry.TryBegin(id, true)) // catalogue checked by WorldStreamer
            {
                if (!FirstRequest.HasValue)
                {
                    FirstRequest = (PlanRevision, sampleVisit, progress, id);
                    UnityEngine.Debug.Log(FormattableString.Invariant(
                        $"[STREAM] speculative first revision={PlanRevision} visit={sampleVisit} meters={progress:F2} id={id}"));
                }
                return true;
            }
            Commitments.Cancel(read);
            read = null;
            return false;
        }

        internal void Finish(LoadCommitments.Read read, TileRetryGate.Outcome outcome)
        {
            if (outcome == TileRetryGate.Outcome.Success) Commitments.MarkReady(read);
            else Commitments.Cancel(read);
            retry.Complete(read.Key.id, outcome);
        }
    }
}
