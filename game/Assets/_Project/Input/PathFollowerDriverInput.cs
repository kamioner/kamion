using UnityEngine;

namespace Game.Controls
{
    /// <summary>
    /// Scripted driver along a polyline (pure pursuit on the horizontal plane) for route measurements and the WorldC
    /// route test. Speed: min(target, per-point limit, curvature limit v = sqrt(a_lat · R)), brakes to a stop at the end.
    /// Allocation-free; the path is set once.
    /// </summary>
    public sealed class PathFollowerDriverInput : IDriverInput, Game.Core.IReplaceableStreamedRoute
    {
        public string Name => "route";
        public bool Enabled { get; set; }

        public float TargetSpeedKmh = 50f;
        public float MaxLateralAccel = 1.5f;     // m/s², comfortable for a loaded artic (WORKING_VALUE)
        public float Wheelbase = 3.7f;
        public float MaxRoadWheelAngleDeg = 40f;
        public float MinLookAhead = 7f;
        public float LookAheadTime = 0.9f;
        public float StopDistance = 25f;
        /// <summary>Cross-track distance above which the 20-segment window counts as lost and the rest of the path is
        /// searched [m] (a lane is 3-3.5 m; a road edge 4-6 m from the route line). WORKING_VALUE (ADR 0350).</summary>
        public float LostDistanceM = 12f;

        Vector3[] m_Points = System.Array.Empty<Vector3>();
        float[] m_S = System.Array.Empty<float>();
        float[] m_LimitKmh = System.Array.Empty<float>();
        int m_Seg;

        public float Progress { get; private set; }
        public float Length => m_S.Length > 0 ? m_S[m_S.Length - 1] : 0f;

        /// <summary>Route distance (m) at which the driver brakes smoothly to a stop and reports <see cref="Finished"/>;
        /// 0 or less = the end of the path (launch argument route_end, gate 3 segments).</summary>
        public float EndS;

        float EffectiveEnd => EndS > 1f ? Mathf.Min(EndS, Length) : Length;

        /// <summary>Starts following from route distance <paramref name="s"/> (vehicle spawned mid-route).</summary>
        public void SeekTo(float s)
        {
            if (m_S.Length < 2) return;
            int i = 0;
            while (i < m_S.Length - 2 && m_S[i + 1] < s) i++;
            m_Seg = i; Progress = Mathf.Clamp(s, 0f, Length); Finished = false;
        }
        public bool Finished { get; private set; }
        public float LastSteer { get; private set; }
        public float CrossTrackError { get; private set; }
        public float CommandedSpeedKmh { get; private set; }

        // RebaseOffset rounds each anchor difference to float before we see it.
        // Even a double sum can miss zero on a closed loop. Bound that residual
        // by binary32 unit roundoff times the distance travelled on each axis.
        struct AxisShift
        {
            public double value;
            double error;

            public void Add(float delta)
            {
                value += delta;
                error += System.Math.Abs((double)delta) / (1 << 24);
                if (System.Math.Abs(value) <= error) this = default;
            }
        }

        AxisShift m_X, m_Y, m_Z;
        (double x, double y, double z)[] m_BasePoints = System.Array.Empty<(double, double, double)>();

        public void SetPath(Vector3[] worldPoints, float[] speedLimitsKmh = null)
        {
            m_Points = worldPoints ?? System.Array.Empty<Vector3>();
            m_BasePoints = new (double, double, double)[m_Points.Length];
            for (int i = 0; i < m_Points.Length; i++)
                m_BasePoints[i] = (m_Points[i].x, m_Points[i].y, m_Points[i].z);
            m_X = m_Y = m_Z = default;
            m_S = new float[m_Points.Length];
            for (int i = 1; i < m_Points.Length; i++)
            {
                Vector3 d = m_Points[i] - m_Points[i - 1]; d.y = 0f;
                m_S[i] = m_S[i - 1] + d.magnitude;
            }
            m_LimitKmh = speedLimitsKmh != null && speedLimitsKmh.Length == m_Points.Length ? speedLimitsKmh : new float[m_Points.Length];
            m_Seg = 0; Progress = 0f; Finished = false;
        }

        /// <summary>Floating-origin rebase (ADR 0235): moves the path with the world. Distances are unchanged.</summary>
        public void Offset(Vector3 offset)
        {
            m_X.Add(offset.x);
            m_Y.Add(offset.y);
            m_Z.Add(offset.z);
            for (int i = 0; i < m_Points.Length; i++)
            {
                var p = m_BasePoints[i];
                m_Points[i] = new Vector3((float)(p.x + m_X.value), (float)(p.y + m_Y.value), (float)(p.z + m_Z.value));
            }
        }

        /// <summary>
        /// Last path point for the world streamer's route continuation (ADR 0235, int-stream-s23). false while disabled,
        /// without a path, or with an explicit end (route_end: a measured segment must stop where it was asked to).
        /// </summary>
        public bool TryGetPathEnd(out Vector3 worldEnd)
        {
            if (!Enabled || m_Points.Length < 2 || EndS > 1f) { worldEnd = default; return false; }
            worldEnd = m_Points[m_Points.Length - 1];
            return true;
        }

        /// <summary>
        /// Appends points to the path (route continues into a streamed tile, ADR 0235). Allocates the new arrays once per
        /// call (a tile event, not the driving loop); keeps the current segment and progress.
        /// </summary>
        public void AppendPath(Vector3[] worldPoints, float[] speedLimitsKmh = null)
        {
            if (worldPoints == null || worldPoints.Length == 0) return;
            int n0 = m_Points.Length, start = 0;
            if (n0 > 0)
            {
                Vector3 d = worldPoints[0] - m_Points[n0 - 1]; d.y = 0f;
                if (d.sqrMagnitude < 0.25f) start = 1;   // first point repeats the seam point
            }
            int add = worldPoints.Length - start;
            var pts = new Vector3[n0 + add];
            var s = new float[n0 + add];
            var lim = new float[n0 + add];
            System.Array.Copy(m_Points, pts, n0);
            System.Array.Copy(m_S, s, n0);
            System.Array.Copy(m_LimitKmh, lim, System.Math.Min(n0, m_LimitKmh.Length));
            for (int k = 0; k < add; k++)
            {
                int i = n0 + k;
                pts[i] = worldPoints[start + k];
                if (i > 0) { Vector3 d = pts[i] - pts[i - 1]; d.y = 0f; s[i] = s[i - 1] + d.magnitude; }
                lim[i] = speedLimitsKmh != null && speedLimitsKmh.Length == worldPoints.Length ? speedLimitsKmh[start + k] : 0f;
            }
            System.Array.Resize(ref m_BasePoints, pts.Length);
            for (int i = n0; i < pts.Length; i++) m_BasePoints[i] = (
                pts[i].x - m_X.value, pts[i].y - m_Y.value, pts[i].z - m_Z.value);
            m_Points = pts; m_S = s; m_LimitKmh = lim;
            Finished = false;
        }

        /// <summary>Search window past the current route distance when re-locating on a replacement path [m].</summary>
        const float ReplaceSearchAheadM = 50f;

        /// <summary>
        /// route-start-s24: swaps the whole path for <paramref name="worldPoints"/> (the world streamer replaces the start
        /// tile's control route by the route link of the trip destination, same first point) and keeps driving from the
        /// point of the new path nearest to the current progress point. Only segments up to the current route distance
        /// + <see cref="ReplaceSearchAheadM"/> are searched (the new path shares the start; a later part of it may pass
        /// close by). false = unchanged (disabled, no path, route_end set, or more than <paramref name="maxOffsetM"/> off
        /// the new path = already past the fork). Allocates the new arrays once (a tile event).
        /// </summary>
        public bool TryReplacePath(Vector3[] worldPoints, float[] speedLimitsKmh, float maxOffsetM)
        {
            if (!Enabled || EndS > 1f || m_Points.Length < 2 || worldPoints == null || worldPoints.Length < 2) return false;
            Vector3 p = Flat(PointAt(Progress));
            float best = float.MaxValue, bestT = 0f, s = 0f, limitS = Progress + ReplaceSearchAheadM;
            int bestSeg = -1;
            for (int i = 0; i < worldPoints.Length - 1 && s <= limitS; i++)
            {
                Vector3 a = Flat(worldPoints[i]), b = Flat(worldPoints[i + 1]);
                Vector3 ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                float d = (a + ab * t - p).sqrMagnitude;
                if (d < best) { best = d; bestSeg = i; bestT = t; }
                s += ab.magnitude;
            }
            if (bestSeg < 0 || best > maxOffsetM * maxOffsetM) return false;
            SetPath(worldPoints, speedLimitsKmh);
            m_Seg = bestSeg;
            Progress = Mathf.Lerp(m_S[bestSeg], m_S[bestSeg + 1], bestT);
            return true;
        }

        public void Sample(float dt, in VehicleFeedback fb, ref DriverIntent intent)
        {
            if (m_Points.Length < 2) return;
            Vector3 p = fb.Position; p.y = 0f;

            // Advance the closest segment monotonically (window of 20 segments).
            float best = float.MaxValue; int bestSeg = m_Seg; float bestT = 0f;
            for (int i = m_Seg; i < Mathf.Min(m_Points.Length - 1, m_Seg + 20); i++)
            {
                Vector3 a = Flat(m_Points[i]), b = Flat(m_Points[i + 1]);
                Vector3 ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                float d = (a + ab * t - p).sqrMagnitude;
                if (d < best) { best = d; bestSeg = i; bestT = t; }
            }
            // ADR 0350: the window found nothing near the vehicle (it stands farther along the path than the window reaches,
            // e.g. a start in the middle of the route without SeekTo): a 20-segment window then locks on a local minimum
            // behind the vehicle and pure pursuit aims ~240 m away = almost no steering (build #9 dk65-06: progress stuck at
            // 102 m, the combination at 340 m drove straight off the bend and rolled over). Re-acquire on the rest of the
            // path - forward only, so a route passing near itself never sends the driver back.
            if (best > LostDistanceM * LostDistanceM)
            {
                for (int i = m_Seg; i < m_Points.Length - 1; i++)
                {
                    Vector3 a = Flat(m_Points[i]), b = Flat(m_Points[i + 1]);
                    Vector3 ab = b - a;
                    float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    float d = (a + ab * t - p).sqrMagnitude;
                    if (d < best) { best = d; bestSeg = i; bestT = t; }
                }
            }
            m_Seg = bestSeg;
            Progress = Mathf.Lerp(m_S[m_Seg], m_S[m_Seg + 1], bestT);
            CrossTrackError = Mathf.Sqrt(best);

            float v = Mathf.Max(0f, fb.ForwardSpeed);
            float ld = Mathf.Max(MinLookAhead, v * LookAheadTime);
            Vector3 target = Flat(PointAt(Progress + ld));
            Vector3 to = target - p;
            Vector3 fwd = fb.Forward; fwd.y = 0f;
            float alpha = Vector3.SignedAngle(fwd, to, Vector3.up) * Mathf.Deg2Rad;
            float delta = Mathf.Atan(2f * Wheelbase * Mathf.Sin(alpha) / Mathf.Max(1f, to.magnitude)) * Mathf.Rad2Deg;
            LastSteer = Mathf.Clamp(delta / MaxRoadWheelAngleDeg, -1f, 1f);

            // Speed: preview curvature over the next 60 m and the posted limit.
            float vMax = TargetSpeedKmh / 3.6f;
            for (float s = 0f; s <= 60f; s += 6f)
            {
                float k = Curvature(Progress + s);
                if (k > 1e-4f)
                {
                    float vc = Mathf.Sqrt(MaxLateralAccel / k);
                    // allow braking at ~1.2 m/s² to reach vc at distance s
                    vMax = Mathf.Min(vMax, Mathf.Sqrt(vc * vc + 2f * 1.2f * s));
                }
                float lim = LimitAt(Progress + s) / 3.6f;
                if (lim > 0f) vMax = Mathf.Min(vMax, Mathf.Sqrt(lim * lim + 2f * 1.2f * s));
            }
            float remaining = EffectiveEnd - Progress;
            if (remaining < StopDistance) vMax = Mathf.Min(vMax, Mathf.Max(0f, remaining - 3f) / StopDistance * 6f);
            Finished = remaining < 4f;
            CommandedSpeedKmh = vMax * 3.6f;

            float e = CommandedSpeedKmh - v * 3.6f;
            intent.Steer = LastSteer;
            intent.SteerActive = true;
            intent.Throttle = Finished ? 0f : Mathf.Clamp01(e * 0.12f);
            intent.Brake = Finished ? 0.6f : e < -3f ? Mathf.Clamp01(-e * 0.06f) : 0f;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        int SegmentAt(float s)
        {
            int i = Mathf.Clamp(m_Seg, 0, m_S.Length - 2);
            while (i < m_S.Length - 2 && m_S[i + 1] < s) i++;
            return i;
        }

        Vector3 PointAt(float s)
        {
            if (s >= Length) return m_Points[m_Points.Length - 1];
            int i = SegmentAt(s);
            float t = Mathf.InverseLerp(m_S[i], m_S[i + 1], s);
            return Vector3.Lerp(m_Points[i], m_Points[i + 1], t);
        }

        float LimitAt(float s) => m_LimitKmh.Length == 0 ? 0f : m_LimitKmh[Mathf.Min(SegmentAt(s), m_LimitKmh.Length - 1)];

        /// <summary>Curvature (1/m) from three points 8 m apart.</summary>
        float Curvature(float s)
        {
            Vector3 a = Flat(PointAt(s - 8f)), b = Flat(PointAt(s)), c = Flat(PointAt(s + 8f));
            float ab = (b - a).magnitude, bc = (c - b).magnitude, ca = (a - c).magnitude;
            float area2 = Mathf.Abs((b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x));
            float den = ab * bc * ca;
            return den > 1e-3f ? 2f * area2 / den : 0f;
        }
    }
}
