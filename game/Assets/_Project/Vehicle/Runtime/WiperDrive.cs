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
        public float SecondsSincePark { get; private set; } = float.PositiveInfinity;
        public float PreviousCycleSeconds { get; private set; }

        WiperMode m_CycleMode;
        float m_Elapsed, m_Wait;
        bool m_Moving;

        public void CycleMode() => Mode = (WiperMode)(((int)Mode + 1) % 4);

        public static float StrokeFraction(float phase) => 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * phase);

        public static Quaternion Rotation(float phase, bool left) =>
            Quaternion.AngleAxis((left ? LeftSweepDegrees : RightSweepDegrees) * StrokeFraction(phase),
                left ? LeftSweepAxis : RightSweepAxis);

        public void Step(float dt)
        {
            if (dt <= 0f) return;
            SecondsSincePark += dt;
            if (m_Moving)
            {
                m_Elapsed += dt;
                if (m_Elapsed < CycleSeconds)
                {
                    Phase = m_Elapsed / CycleSeconds;
                    return;
                }
                m_Moving = false;
                Phase = 0f;
                Parks++;
                PreviousCycleSeconds = CycleSeconds;
                SecondsSincePark = m_Elapsed - CycleSeconds;
                if (Mode == WiperMode.Intermittent && m_CycleMode == Mode)
                {
                    m_Wait = IntermittentPause - SecondsSincePark;
                    return;
                }
            }
            else if (Mode == WiperMode.Intermittent && m_Wait > 0f)
            {
                m_Wait -= dt;
                if (m_Wait > 0f) return;
            }

            m_Wait = 0f;
            if (Mode == WiperMode.Off) return;
            m_CycleMode = Mode;
            CycleSeconds = Mode == WiperMode.Fast ? FastSeconds : SlowSeconds;
            m_Moving = true;
            m_Elapsed = 0f;
            Starts++;
        }
    }
}
