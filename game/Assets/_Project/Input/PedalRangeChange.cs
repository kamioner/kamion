namespace Game.Controls
{
    /// <summary>Raw pedal ranges from two independent calibration sessions.</summary>
    public readonly struct PedalRangeChange
    {
        public readonly float BeforeMin, BeforeMax;
        public readonly float AfterMin, AfterMax;
        public float SpanDelta => (AfterMax - AfterMin) - (BeforeMax - BeforeMin);

        private PedalRangeChange(AxisCalibrator before, AxisCalibrator after)
        {
            BeforeMin = before.Min;
            BeforeMax = before.Max;
            AfterMin = after.Min;
            AfterMax = after.Max;
        }

        /// <summary>Copy the calibrator before Reset, then pass the resumed series as after.</summary>
        public static bool TryCompare(AxisCalibrator before, AxisCalibrator after, out PedalRangeChange change)
        {
            if (!before.HasSample || !after.HasSample)
            {
                change = default;
                return false;
            }

            change = new PedalRangeChange(before, after);
            return true;
        }
    }
}
