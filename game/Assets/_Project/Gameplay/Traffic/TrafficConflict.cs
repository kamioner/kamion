using System;
using System.Collections.Generic;

namespace Game.Gameplay.Traffic
{
    // One junction, one simulation thread. A shared pair of swept paths defines
    // a conflict zone. Holding a path claims every incident zone and its exit.
    public sealed class TrafficConflict
    {
        public enum Result { Invalid, ExitBlocked, Occupied, Granted }

        public sealed class Request : IComparable<Request>
        {
            public readonly int Id;
            public readonly TrafficConnector Path;
            public readonly float Length;
            public float FreeExit;
            public long WaitingSince;
            public int Priority;
            public Result Decision { get; internal set; }

            public Request(int id, TrafficConnector path, float length)
            {
                Id = id;
                Path = path;
                Length = length;
            }

            public int CompareTo(Request other)
            {
                int order = other.Priority.CompareTo(Priority);
                if (order != 0) return order;
                order = WaitingSince.CompareTo(other.WaitingSince);
                return order != 0 ? order : Id.CompareTo(other.Id);
            }
        }

        readonly TrafficConnector[] paths;
        readonly bool[,] conflicts;
        readonly int?[] owners;
        public int Active { get; private set; }

        public TrafficConflict(params TrafficConnector[] connectors)
        {
            paths = (TrafficConnector[])connectors.Clone();
            owners = new int?[paths.Length];
            conflicts = new bool[paths.Length, paths.Length];
            for (int i = 0; i < paths.Length; i++)
            {
                if (paths[i] == null) throw new ArgumentException(nameof(connectors));
                var a = paths[i].To;
                for (int j = 0; j <= i; j++)
                {
                    var b = paths[j].To;
                    conflicts[i, j] = conflicts[j, i] =
                        (a.Level == b.Level && a.Directed == b.Directed && a.Lane == b.Lane)
                        || paths[i].ConflictsWith(paths[j]);
                }
            }
        }

        // Submit eligible approaches once per snapshot, one request per agent.
        // FreeExit is contiguous space beyond the junction after clearance.
        public void Resolve(List<Request> requests)
        {
            requests.Sort();
            foreach (var request in requests) request.Decision = Claim(request);
        }

        Result Claim(Request request)
        {
            int path = Array.IndexOf(paths, request.Path);
            if (path < 0 || !(request.Length > 0) || float.IsInfinity(request.Length))
                return Result.Invalid;
            if (!(request.FreeExit >= request.Length)) return Result.ExitBlocked;
            for (int i = 0; i < owners.Length; i++)
                if (owners[i].HasValue && (owners[i] == request.Id || conflicts[path, i]))
                    return Result.Occupied;

            owners[path] = request.Id;
            Active++;
            return Result.Granted;
        }

        // Signed distance of the rearmost point (including trailer) past the exit.
        public bool Release(int id, float tailBeyondExit)
        {
            if (!(tailBeyondExit > 0) || float.IsInfinity(tailBeyondExit)) return false;
            int path = Array.IndexOf(owners, (int?)id);
            if (path < 0) return false;
            owners[path] = null;
            Active--;
            return true;
        }
    }
}
