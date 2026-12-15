using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.World.Streaming
{
    /// <summary>Ready work in data-defined units, independent of the streamer's elapsed-time cap.</summary>
    public sealed class ActivationQueue
    {
        public readonly struct Group
        {
            public readonly string Id;
            public readonly int Cost;
            public readonly bool Road;
            public readonly Action Activate;

            public Group(string id, int cost, bool road, Action activate)
            {
                Id = id;
                Cost = cost;
                Road = road;
                Activate = activate;
            }
        }

        readonly Queue<Group> roads = new Queue<Group>();
        readonly Queue<Group> details = new Queue<Group>();
        readonly int limit;
        int? lastFrame;

        public long FrameCost { get; private set; }
        public int Pending => roads.Count + details.Count;
        public event Action<Group> OverBudget;

        // Zero explicitly selects the unlimited baseline.
        public ActivationQueue(int unitsPerFrame)
        {
            if (unitsPerFrame < 0) throw new ArgumentOutOfRangeException(nameof(unitsPerFrame));
            limit = unitsPerFrame;
        }

        public void Enqueue(Group group)
        {
            if (group.Cost <= 0 || group.Activate == null) throw new ArgumentException(nameof(group));
            (group.Road ? roads : details).Enqueue(group);
        }

        public void RunFrame(int frame)
        {
            if (lastFrame != frame)
            {
                lastFrame = frame;
                FrameCost = 0;
            }
            while (Pending != 0)
            {
                var queue = roads.Count != 0 ? roads : details;
                var group = queue.Peek();
                if (limit != 0 && FrameCost != 0 && FrameCost + group.Cost > limit) return;
                queue.Dequeue();
                FrameCost += group.Cost;
                group.Activate();
                if (limit != 0 && group.Cost > limit) OverBudget?.Invoke(group);
            }
        }

        // The streamer owns chunk order and Ready. Supply independent work for the
        // current chunk only. Repeated polls must neither refill nor reset its budget.
        public void FollowRoute(WorldStreamer streamer, RoutePrefetch plan,
            Func<string, int, IEnumerable<Group>> readyGroups)
        {
            if (readyGroups == null) throw new ArgumentNullException(nameof(readyGroups));
            if (streamer.allowChunk != null || Pending != 0) throw new InvalidOperationException();
            streamer.FollowRoute(plan);
            bool waiting = false;
            streamer.allowChunk = (tile, chunk) =>
            {
                if (!waiting)
                {
                    foreach (var group in readyGroups(tile, chunk)) Enqueue(group);
                    waiting = true;
                }
                RunFrame(Time.frameCount);
                waiting = Pending != 0;
                return !waiting;
            };
        }
    }
}
