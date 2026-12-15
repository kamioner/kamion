using System;
using UnityEngine;

namespace Game.World.Streaming
{
    /// <summary>Install once after Init, before the first FollowRoute. Scene names and
    /// their content tier are fixed for the lifetime of the streamer's tile table.</summary>
    public sealed class LoadPromotion : IDisposable
    {
        readonly WorldStreamer streamer;
        readonly string tier;
        readonly int urgentPriority;

        public LoadPromotion(WorldStreamer streamer, int urgentPriority = 1) // WORKING_VALUE
        {
            if (streamer == null) throw new ArgumentNullException(nameof(streamer));
            if (streamer.Graph == null) throw new InvalidOperationException("Initialize the streamer first.");
            this.streamer = streamer;
            this.urgentPriority = urgentPriority;
            tier = streamer.contentTier;
            streamer.promoteLoad += Promote;
        }

        // BranchDemand has already selected the next ID. The streamer owns the
        // operation, activation gate and lease, including the last axle check.
        void Promote(string id, AsyncOperation operation)
        {
            if (operation == null || operation.isDone || streamer.contentTier != tier ||
                id != streamer.NextVisit || streamer.StateOf(id) != TileState.Loading) return;

            if (operation.priority < urgentPriority) operation.priority = urgentPriority;
        }

        public void Dispose() => streamer.promoteLoad -= Promote;
    }
}
