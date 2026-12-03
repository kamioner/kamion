using UnityEngine;

namespace Game.Vehicle.Runtime
{
    public enum WiperMode : byte { Off, Intermittent, Slow, Fast }

    /// <summary>One clock for the outbound and return stroke, the park contact and the intermittent dwell.</summary>
    public sealed class WiperDrive
    {
        // WORKING_VALUE, seconds per round trip and parked seconds between intermittent sweeps.
        public const float SlowSeconds = 1.2f, FastSeconds = 0.8f, IntermittentPause = 2.4f;
        // WORKING_VALUE, around the calibrated axes of the imported TRAKT pivots. The left blade
        // stops short of the A-pillar; both reverse at the same instant.
        public const float LeftSweepDegrees = 72f, RightSweepDegrees = 95f;
        // TRAKT authored_overrides, in the parked FBX pivot frames. The original left spindle
        // follows the wrapped cowl and turns the rubber into the windscreen near reversal.
        public static readonly Vector3 LeftSweepAxis = new Vector3(-0.09159f, 0.98814f, -0.12323f).normalized;
        public static readonly Vector3 RightSweepAxis = new Vector3(-0.00001f, 0.99982f, -0.01921f).normalized;

        public WiperMode Mode { get; private set; }
        public float CycleSeconds { get; private set; }
        public float Phase { get; private set; }
        public int Starts { get; private set; }
        public int Parks { get; private set; }
        public float SecondsSincePark => (float)m_SecondsSincePark;
        public float PreviousCycleSeconds { get; private set; }

        WiperMode m_CycleMode;
        double m_Elapsed, m_Wait;
        double m_SecondsSincePark = double.PositiveInfinity;
        bool m_Moving;

        public void CycleMode() => Mode = (WiperMode)(((int)Mode + 1) % 4);

        public static float StrokeFraction(float phase) => 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * phase);

        public static Quaternion Rotation(float phase, bool left) =>
            Quaternion.AngleAxis((left ? LeftSweepDegrees : RightSweepDegrees) * StrokeFraction(phase),
                left ? LeftSweepAxis : RightSweepAxis);

        public void Step(float dt)
        {
            if (!(dt > 0f) || float.IsInfinity(dt)) return;

            // Apply the selected mode at the start of the interval when parked.
            // Consume any time past a park contact or dwell in the following state.
            double remaining = dt;
            m_SecondsSincePark += remaining;
            while (true)
            {
                if (!m_Moving)
                {
                    if (Mode == WiperMode.Intermittent && m_Wait > 0.0)
                    {
                        if (remaining < m_Wait)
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
                if (remaining < untilPark)
                {
                    m_Elapsed += remaining;
                    Phase = (float)(m_Elapsed / CycleSeconds);
                    return;
                }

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
