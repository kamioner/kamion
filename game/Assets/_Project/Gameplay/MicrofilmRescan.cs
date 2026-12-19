using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class MicrofilmRescan
    {
        public readonly struct Frames
        {
            public readonly int First, Last;

            public Frames(int first, int last)
            {
                First = first;
                Last = last;
            }

            internal bool Valid => First >= 0 && Last >= First;
        }

        public readonly struct Reel
        {
            public readonly string Id;
            public readonly Frames Range;

            public Reel(string id, int first, int last)
            {
                Id = id;
                Range = new Frames(first, last);
            }
        }

        // One collection per call. Null pickups indicate a blocked operation.
        // An empty list means no reel intersects the reports.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string Id, long Count)> Pickups)
            Plan(CargoFit.Feature? declared, IReadOnlyList<Reel> reels, IReadOnlyList<Frames> reports)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (reels == null) throw new ArgumentNullException(nameof(reels));
            if (reports == null) throw new ArgumentNullException(nameof(reports));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var reel in reels)
                if (string.IsNullOrWhiteSpace(reel.Id) || !ids.Add(reel.Id) || !reel.Range.Valid)
                    throw new ArgumentException("Expected unique reel IDs and valid ranges.", nameof(reels));

            var sorted = new List<Frames>(reports);
            foreach (var range in sorted)
                if (!range.Valid)
                    throw new ArgumentException("Expected 0 <= first <= last.", nameof(reports));
            sorted.Sort((a, b) => a.First.CompareTo(b.First));

            var merged = new List<Frames>();
            foreach (var range in sorted)
            {
                int i = merged.Count - 1;
                if (i < 0 || range.First > merged[i].Last)
                    merged.Add(range);
                else if (range.Last > merged[i].Last)
                    merged[i] = new Frames(merged[i].First, range.Last);
            }

            var pickups = new List<(string Id, long Count)>();
            foreach (var reel in reels)
            {
                long count = 0;
                for (int i = FirstPossible(merged, reel.Range.First); i < merged.Count; i++)
                {
                    if (merged[i].First > reel.Range.Last) break;
                    int first = Math.Max(merged[i].First, reel.Range.First);
                    int last = Math.Min(merged[i].Last, reel.Range.Last);
                    // Disjoint intersections total at most int.MaxValue + 1 frames.
                    count += (long)last - first + 1;
                }
                if (count > 0) pickups.Add((reel.Id, count));
            }
            pickups.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            return (status, pickups.AsReadOnly());
        }

        private static int FirstPossible(List<Frames> merged, int first)
        {
            int low = 0, high = merged.Count;
            while (low < high)
            {
                int mid = low + (high - low) / 2;
                if (merged[mid].Last < first) low = mid + 1;
                else high = mid;
            }
            return low;
        }
    }
}
