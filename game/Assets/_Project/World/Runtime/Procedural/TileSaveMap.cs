using System;
using System.Collections.Generic;
using System.Numerics;

namespace TileLab
{
    /// <summary>ADR 0546. One immutable index per graph package, including the retained package.</summary>
    public sealed class TileSaveMap
    {
        public readonly struct Anchor
        {
            public readonly uint Version;
            public readonly string Hash;
            public readonly long SegmentId;
            public readonly int StationCm;

            public Anchor(uint version, string hash, long segmentId, int stationCm)
            {
                Version = version;
                Hash = hash;
                SegmentId = segmentId;
                StationCm = stationCm;
            }
        }

        // Local E,U,N metres on the lane centre, ordered in travel direction.
        public readonly struct Sample
        {
            public readonly int StationCm;
            public readonly Vector3 Point;

            public Sample(int stationCm, Vector3 point)
            {
                StationCm = stationCm;
                Point = point;
            }
        }

        public sealed class Segment
        {
            public readonly long Id;
            // Stable across renumbering. Includes source, part, lane and direction.
            public readonly long DirectedLaneKey;
            readonly Sample[] samples;
            internal int LengthCm => samples[samples.Length - 1].StationCm;

            public Segment(long id, long directedLaneKey, params Sample[] centre)
            {
                if (centre == null || centre.Length < 2 || centre[0].StationCm != 0)
                    throw new ArgumentException("Expected a lane starting at station zero.", nameof(centre));

                Id = id;
                DirectedLaneKey = directedLaneKey;
                samples = (Sample[])centre.Clone();
                for (int i = 1; i < samples.Length; i++)
                {
                    Vector3 delta = samples[i].Point - samples[i - 1].Point;
                    if (samples[i].StationCm <= samples[i - 1].StationCm ||
                        !(delta.X * delta.X + delta.Z * delta.Z > 0) ||
                        !(delta.LengthSquared() <= float.MaxValue))
                        throw new ArgumentException("Invalid directed lane sample.", nameof(centre));
                }
            }

            internal void Evaluate(int cm, out Vector3 position, out Vector3 forward)
            {
                int lo = 0, hi = samples.Length - 1;
                while (hi - lo > 1)
                {
                    int mid = lo + (hi - lo) / 2;
                    if (samples[mid].StationCm <= cm) lo = mid;
                    else hi = mid;
                }

                Sample a = samples[lo], b = samples[hi];
                float t = (float)(cm - a.StationCm) / (b.StationCm - a.StationCm);
                position = Vector3.Lerp(a.Point, b.Point, t);
                forward = Vector3.Normalize(b.Point - a.Point);
            }
        }

        public enum Result { Exact, Migrated, SafeStart }

        readonly uint version;
        readonly string hash;
        readonly Dictionary<long, Segment> byId = new Dictionary<long, Segment>();
        readonly Dictionary<long, Segment> byLane = new Dictionary<long, Segment>();
        readonly Anchor safeStart;

        // Supply a verified package hash and a designated drivable start in this package.
        public TileSaveMap(uint version, string hash, IEnumerable<Segment> segments,
            long startId, int startCm)
        {
            if (string.IsNullOrWhiteSpace(hash)) throw new ArgumentException(nameof(hash));
            this.version = version;
            this.hash = hash;
            foreach (Segment segment in segments)
            {
                byId.Add(segment.Id, segment);
                // Ambiguous correspondence must never depend on insertion order.
                if (byLane.ContainsKey(segment.DirectedLaneKey))
                    byLane[segment.DirectedLaneKey] = null;
                else
                    byLane.Add(segment.DirectedLaneKey, segment);
            }

            safeStart = new Anchor(version, hash, startId, startCm);
            if (!TryFind(safeStart, out _))
                throw new ArgumentException("Invalid safe start.", nameof(startId));
        }

        bool TryFind(Anchor anchor, out Segment segment)
        {
            segment = null;
            return anchor.Version == version && anchor.Hash == hash &&
                byId.TryGetValue(anchor.SegmentId, out segment) &&
                anchor.StationCm >= 0 && anchor.StationCm <= segment.LengthCm;
        }

        /// <summary>Call on the target package. Pass the save's package as source in either direction.</summary>
        public Result Restore(Anchor saved, TileSaveMap source, out Anchor resolved,
            out Vector3 position, out Vector3 forward)
        {
            Result result = Result.SafeStart;
            resolved = safeStart;
            if (TryFind(saved, out Segment target))
            {
                resolved = saved;
                result = Result.Exact;
            }
            else if (source != null && source.TryFind(saved, out Segment old) &&
                source.byLane[old.DirectedLaneKey] != null &&
                byLane.TryGetValue(old.DirectedLaneKey, out target) && target != null)
            {
                // Same directed part and endpoints. Preserve progress if resampling changed length.
                int cm = (int)Math.Round((decimal)saved.StationCm * target.LengthCm / old.LengthCm,
                    MidpointRounding.ToEven);
                old.Evaluate(saved.StationCm, out _, out Vector3 before);
                target.Evaluate(cm, out _, out Vector3 after);
                if (before.X * after.X + before.Z * after.Z > 0)
                {
                    resolved = new Anchor(version, hash, target.Id, cm);
                    result = Result.Migrated;
                }
            }

            byId[resolved.SegmentId].Evaluate(resolved.StationCm, out position, out forward);
            return result;
        }
    }
}
