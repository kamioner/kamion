using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class WindowRackPairs
    {
        public readonly struct Pair
        {
            public readonly string FrameId;
            public readonly string GlassId;

            public Pair(string frameId, string glassId)
            {
                FrameId = frameId;
                GlassId = glassId;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Pair> Pairs { get; }
            public IReadOnlyList<string> FreeFrames { get; }
            public IReadOnlyList<string> FreeGlass { get; }

            internal Plan(List<Pair> pairs, List<string> frames, List<string> glass)
            {
                Pairs = pairs.AsReadOnly();
                FreeFrames = frames.AsReadOnly();
                FreeGlass = glass.AsReadOnly();
            }
        }

        // Invalid definitions throw. A valid inventory with no matches keeps all IDs free.
        public static (CargoFit.Verdict Verdict, Plan Plan) Solve(CargoFit.Feature? declared,
            IEnumerable<string> frames, IEnumerable<string> glass, IEnumerable<Pair> allowed)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            var frameIds = ReadIds(frames, nameof(frames));
            var glassIds = ReadIds(glass, nameof(glass));
            if (allowed == null) throw new ArgumentNullException(nameof(allowed));

            var options = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (string frame in frameIds)
                options.Add(frame, new SortedSet<string>(StringComparer.Ordinal));

            foreach (var pair in allowed)
            {
                if (!frameIds.Contains(pair.FrameId) || !glassIds.Contains(pair.GlassId))
                    throw new ArgumentException("Unknown frame or glass ID.", nameof(allowed));
                if (!options[pair.FrameId].Add(pair.GlassId))
                    throw new ArgumentException("Duplicate pair.", nameof(allowed));
            }

            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            var assigned = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string frame in frameIds)
                Augment(frame, options, owner, assigned);

            var pairs = new List<Pair>();
            var freeFrames = new List<string>();
            foreach (string frame in frameIds)
            {
                if (assigned.TryGetValue(frame, out string pane))
                    pairs.Add(new Pair(frame, pane));
                else
                    freeFrames.Add(frame);
            }
            glassIds.ExceptWith(owner.Keys);
            return (verdict, new Plan(pairs, freeFrames, new List<string>(glassIds)));
        }

        private static SortedSet<string> ReadIds(IEnumerable<string> ids, string parameter)
        {
            if (ids == null) throw new ArgumentNullException(parameter);
            var result = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !result.Add(id))
                    throw new ArgumentException("Blank or duplicate ID.", parameter);
            return result;
        }

        // Process roots and neighbours in ordinal order. BFS prefers shorter reassignments.
        // Each occupied pane leads to just one frame, so its predecessor suffices.
        private static void Augment(string root, Dictionary<string, SortedSet<string>> options,
            Dictionary<string, string> owner, Dictionary<string, string> assigned)
        {
            var previous = new Dictionary<string, string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            queue.Enqueue(root);
            while (queue.Count > 0)
            {
                string frame = queue.Dequeue();
                foreach (string pane in options[frame])
                {
                    if (!previous.TryAdd(pane, frame)) continue;
                    if (owner.TryGetValue(pane, out string occupiedBy))
                    {
                        queue.Enqueue(occupiedBy);
                        continue;
                    }

                    // Flip the alternating path only after finding a free pane.
                    string next = pane;
                    while (next != null)
                    {
                        string source = previous[next];
                        assigned.TryGetValue(source, out string old);
                        assigned[source] = next;
                        owner[next] = source;
                        next = old;
                    }
                    return;
                }
            }
        }
    }
}
