using System;

namespace Game.Telemetry
{
    /// <summary>Statistics for one named stage in a single PC metrics run.</summary>
    public readonly struct DeliveryFrameWindow
    {
        public string Stage { get; }
        public int StartInclusive { get; }
        public int EndExclusive { get; }
        public int Count => EndExclusive - StartInclusive;
        public bool HasData => Count > 0;
        public float? MaxMs { get; }

        /// <summary>
        /// Pass the recorded portion of one run in original frame order, indexed from zero.
        /// Adjacent stages share a boundary index. An empty stage has no maximum.
        /// </summary>
        public DeliveryFrameWindow(string stage, ReadOnlySpan<float> frameTimesMs,
            int startInclusive, int endExclusive)
        {
            if (string.IsNullOrWhiteSpace(stage))
                throw new ArgumentException("A stage name is required.", nameof(stage));
            if (startInclusive < 0 || startInclusive > frameTimesMs.Length)
                throw new ArgumentOutOfRangeException(nameof(startInclusive));
            if (endExclusive < startInclusive || endExclusive > frameTimesMs.Length)
                throw new ArgumentOutOfRangeException(nameof(endExclusive));

            Stage = stage;
            StartInclusive = startInclusive;
            EndExclusive = endExclusive;
            float max = 0f;
            for (int i = startInclusive; i < endExclusive; i++)
            {
                float ms = frameTimesMs[i];
                if (ms < 0f || float.IsNaN(ms) || float.IsInfinity(ms))
                    throw new ArgumentException($"Invalid frame time at index {i}.", nameof(frameTimesMs));
                if (ms > max) max = ms;
            }
            MaxMs = endExclusive == startInclusive ? (float?)null : max;
        }
    }
}
