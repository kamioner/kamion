using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmReelPick
    {
        public readonly struct Reel
        {
            public readonly string Id;
            public readonly int First;
            public readonly int Last;

            public Reel(string id, int first, int last)
            {
                Id = id;
                First = first;
                Last = last;
            }
        }

        public sealed class Selection
        {
            public IReadOnlyList<string> ReelIds { get; }
            public IReadOnlyList<int> MissingFrames { get; }

            internal Selection(List<string> ids, List<int> missing)
            {
                ReelIds = ids.AsReadOnly();
                MissingFrames = missing.AsReadOnly();
            }
        }

        // One collection per call. Frames are nonnegative and repeated requests count once.
        // A blocked cargo returns null selection. Invalid data throws after the cargo check.
        public static (CargoFit.Verdict Status, Selection Result) Pick(
            CargoFit.Feature? declared, IEnumerable<int> requested, IEnumerable<Reel> copies)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (requested == null) throw new ArgumentNullException(nameof(requested));
            if (copies == null) throw new ArgumentNullException(nameof(copies));

            var frames = new SortedSet<int>();
            foreach (int frame in requested)
            {
                if (frame < 0) throw new ArgumentOutOfRangeException(nameof(requested));
                frames.Add(frame);
            }

            var reels = new List<Reel>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var reel in copies)
            {
                if (string.IsNullOrWhiteSpace(reel.Id) || !ids.Add(reel.Id))
                    throw new ArgumentException("Expected unique nonblank reel IDs.", nameof(copies));
                if (reel.First < 0 || reel.Last < reel.First)
                    throw new ArgumentOutOfRangeException(nameof(copies));
                reels.Add(reel);
            }
            reels.Sort((a, b) => a.First.CompareTo(b.First));

            var chosen = new List<string>();
            var missing = new List<int>();
            int next = 0;
            int coveredThrough = -1;
            foreach (int frame in frames)
            {
                if (frame <= coveredThrough) continue;

                // All earlier candidates end before this frame. The farthest end
                // covers every later request that any other current candidate could.
                Reel? best = null;
                while (next < reels.Count && reels[next].First <= frame)
                {
                    var candidate = reels[next++];
                    if (candidate.Last < frame) continue;
                    if (!best.HasValue || candidate.Last > best.Value.Last ||
                        (candidate.Last == best.Value.Last &&
                         string.CompareOrdinal(candidate.Id, best.Value.Id) < 0))
                        best = candidate;
                }

                if (!best.HasValue)
                {
                    missing.Add(frame);
                    continue;
                }
                chosen.Add(best.Value.Id);
                coveredThrough = best.Value.Last;
            }
            return (status, new Selection(chosen, missing));
        }
    }
}
