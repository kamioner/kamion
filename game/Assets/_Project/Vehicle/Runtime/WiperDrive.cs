using System;
using UnityEngine;

namespace Game.Vehicle.Runtime
{
    public enum WiperMode : byte { Off, Intermittent, Slow, Fast }

    /// <summary>One clock for the outbound and return stroke, the park contact and the intermittent dwell.</summary>
    public sealed class WiperDrive
    {
        // WORKING_VALUE, seconds per round trip and parked seconds between intermittent sweeps.
        public const float SlowSeconds = 1.2f, FastSeconds = 0.8f, IntermittentPause = 2.4f;
        // WORKING_VALUE, local +Y of the imported TRAKT pivots. The left blade
        // stops short of the A-pillar; both reverse at the same instant.
        public const float LeftSweepDegrees = 72f, RightSweepDegrees = 95f;
        // Nominally equal float frame sequences can straddle the same time boundary.
        const double BoundaryToleranceSeconds = 1e-6;

        public WiperMode Mode { get; private set; }
        public float CycleSeconds { get; private set; }
        public float Phase { get; private set; }
        public int Starts { get; private set; }
        public int Parks { get; private set; }
        public float SecondsSincePark => (float)Math.Max(0.0, m_SecondsSincePark);
        public float PreviousCycleSeconds { get; private set; }

        WiperMode m_CycleMode;
        double m_Elapsed, m_Wait;
        double m_SecondsSincePark = double.PositiveInfinity;
        bool m_Moving;

        /// <summary>In-memory copy of the simulation clocks. All instance fields are value types.</summary>
        public sealed class Snapshot
        {
            readonly WiperDrive state;

            internal Snapshot(WiperDrive source) => state = source.Copy();

            public WiperDrive Restore() => state.Copy();
        }

        WiperDrive Copy() => (WiperDrive)MemberwiseClone();

        public Snapshot CaptureSnapshot() => new Snapshot(this);

        public void CycleMode() => Mode = (WiperMode)(((int)Mode + 1) % 4);

        public static float StrokeFraction(float phase) => 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * phase);

        public static Quaternion Rotation(float phase, float sweepDegrees) =>
            Quaternion.AngleAxis(sweepDegrees * StrokeFraction(phase), Vector3.up);

        public void Step(float dt)
        {
            if (!(dt > 0f) || float.IsInfinity(dt)) return;

            double remaining = dt;
            m_SecondsSincePark += remaining;
            while (true)
            {
                if (!m_Moving)
                {
                    if (Mode == WiperMode.Intermittent && m_Wait > 0.0)
                    {
                        if (remaining + BoundaryToleranceSeconds < m_Wait)
                        {
                            m_Wait -= remaining;
                            return;
                        }
                        remaining -= m_Wait;
                    }

                    m_Wait = 0.0;
                    if (Mode == WiperMode.Off) return;
                    m_CycleMode = Mode;
                    CycleSeconds = Mode == WiperMode.Fast ? FastSeconds : SlowSeconds;
                    m_Moving = true;
                    m_Elapsed = 0.0;
                    Starts++;
                }

                double untilPark = CycleSeconds - m_Elapsed;
                if (remaining + BoundaryToleranceSeconds < untilPark)
                {
                    m_Elapsed += remaining;
                    Phase = (float)(Math.Max(0.0, m_Elapsed) / CycleSeconds);
                    return;
                }

                // Keep a signed remainder when the tolerance resolves an early boundary.
                // The next state absorbs it, so early transitions cannot add time.
                remaining -= untilPark;
                m_Moving = false;
                Phase = 0f;
                Parks++;
                PreviousCycleSeconds = CycleSeconds;
                m_SecondsSincePark = remaining;
                if (Mode == WiperMode.Intermittent && m_CycleMode == Mode)
                    m_Wait = IntermittentPause;
            }
        }
    }
}
