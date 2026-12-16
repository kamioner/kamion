using System;
using Footprint = Game.Gameplay.DockEnvelope.Footprint;

namespace Game.Gameplay
{
    /// <summary>Current uninterrupted run through the last simulation sample.</summary>
    public readonly struct DockHoldWindow
    {
        /// <summary>Null for empty history, a missing last pose or a trailer outside.</summary>
        public double? StartSeconds { get; }
        public double DurationSeconds { get; }

        private DockHoldWindow(double start, double end)
        {
            StartSeconds = start;
            DurationSeconds = end - start;
        }

        /// <summary>Use geometric centres in metres and yaw in radians from +Z towards +X.
        /// Null trailer breaks the run. Times must be finite, nonnegative and strictly increasing.
        /// Invalid inputs throw ArgumentException or a subclass.</summary>
        public static DockHoldWindow Evaluate(Footprint dock, double toleranceMetres,
            double maxGapSeconds, ReadOnlySpan<(double Seconds, Footprint? Trailer)> samples)
        {
            if (!Valid(dock)) throw new ArgumentException("Invalid dock footprint.", nameof(dock));
            if (!Finite(toleranceMetres) || toleranceMetres < 0 ||
                !Finite(dock.Width + dock.Length + toleranceMetres))
                throw new ArgumentOutOfRangeException(nameof(toleranceMetres));
            if (!Finite(maxGapSeconds) || maxGapSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(maxGapSeconds));

            double previous = -1;
            double? start = null;
            foreach (var (time, trailer) in samples)
            {
                if (!Finite(time) || time < 0 || time <= previous)
                    throw new ArgumentException("Invalid simulation time or order.", nameof(samples));
                if (trailer.HasValue && !Valid(trailer.Value))
                    throw new ArgumentException("Invalid trailer footprint.", nameof(samples));

                if (!trailer.HasValue || !DockEnvelope.Fits(dock, trailer.Value, toleranceMetres))
                    start = null;
                else if (!start.HasValue || time - previous > maxGapSeconds)
                    start = time;

                previous = time;
            }
            return start.HasValue ? new DockHoldWindow(start.Value, previous) : default;
        }

        private static bool Valid(Footprint f) =>
            Finite(f.X) && Finite(f.Z) && Finite(f.Yaw) &&
            Finite(f.Width) && f.Width > 0 && Finite(f.Length) && f.Length > 0;

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
