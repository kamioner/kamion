using System;
using System.Collections.Generic;

namespace Game.World.Streaming
{
    /// <summary>One streaming session, called on the owning thread. IDs identify reusable
    /// resources. Only Select changes the ordered demand, never a download callback.</summary>
    public sealed class BranchDemand
    {
        public sealed class Request
        {
            public string Id { get; }
            public long Revision { get; }

            internal Request(string id, long revision)
            {
                Id = id;
                Revision = revision;
            }
        }

        readonly Dictionary<string, Request> pending = new Dictionary<string, Request>();
        readonly HashSet<string> ready = new HashSet<string>();
        // Selection belongs to this caller. The session owns pending and ready
        // resources independently, including reads shared across plan changes.
        readonly List<string> selected = new List<string>();
        readonly HashSet<string> unique = new HashSet<string>();

        public long Revision { get; private set; }

        /// <summary>Replace the plan in priority order, including any shared approach.
        /// An empty plan clears demand without cancelling downloads.</summary>
        public void Select(params string[] orderedIds)
        {
            if (orderedIds == null) throw new ArgumentNullException(nameof(orderedIds));
            foreach (string id in orderedIds)
                if (string.IsNullOrEmpty(id)) throw new ArgumentException("Missing resource ID.", nameof(orderedIds));

            selected.Clear();
            unique.Clear();
            foreach (string id in orderedIds)
                if (unique.Add(id)) selected.Add(id);
            Revision++;
        }

        public bool IsReady(string id) => ready.Contains(id);

        public bool TryStart(out Request request)
        {
            foreach (string id in selected)
            {
                if (ready.Contains(id) || pending.ContainsKey(id)) continue;
                request = new Request(id, Revision);
                pending.Add(id, request);
                return true;
            }
            request = null;
            return false;
        }

        /// <summary>Returns true only for the exact outstanding request. Even an earlier
        /// revision can supply a resource needed again. Failures allow a fresh attempt.</summary>
        public bool Complete(Request request, bool success)
        {
            if (request == null || !pending.TryGetValue(request.Id, out var active) || active != request)
                return false;

            pending.Remove(request.Id);
            if (success) ready.Add(request.Id);
            return true;
        }

        public void Evict(string id) => ready.Remove(id);
    }
}
