using System;

namespace Game.Gameplay
{
    // One instance per axle and joint. All positions are global longitudinal
    // coordinates in metres on the same road, increasing in the +1 direction.
    public sealed class AxleJointCue
    {
        public readonly struct Impulse
        {
            public readonly int AxleId;
            public readonly int JointId;
            public readonly int Direction;

            internal Impulse(int axleId, int jointId, int direction)
            {
                AxleId = axleId;
                JointId = jointId;
                Direction = direction;
            }
        }

        readonly int m_AxleId;
        readonly int m_JointId;
        readonly double m_JointM;
        readonly double m_ToleranceM;
        int m_Side;

        public AxleJointCue(int axleId, int jointId, double globalJointM, double toleranceM)
        {
            if (!(toleranceM >= 0) || double.IsInfinity(toleranceM))
                throw new ArgumentOutOfRangeException(nameof(toleranceM));
            if (double.IsNaN(globalJointM) || double.IsInfinity(globalJointM))
                throw new ArgumentOutOfRangeException(nameof(globalJointM));
            m_AxleId = axleId;
            m_JointId = jointId;
            m_JointM = globalJointM;
            m_ToleranceM = toleranceM;
        }

        // Supply both contacts from the same tick. Keep the last confirmed
        // side throughout the closed tolerance band, including exact contact.
        public Impulse? Sample(double globalLeftM, double globalRightM)
        {
            double offset = ((globalLeftM - m_JointM) + (globalRightM - m_JointM)) * 0.5;
            if (double.IsNaN(offset) || double.IsInfinity(offset) || Math.Abs(offset) <= m_ToleranceM)
                return null;

            int previous = m_Side;
            m_Side = Math.Sign(offset);
            if (previous == 0 || previous == m_Side)
                return null;

            return new Impulse(m_AxleId, m_JointId, m_Side);
        }
    }
}
