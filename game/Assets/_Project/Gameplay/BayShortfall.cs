using System;

namespace Game.Gameplay
{
    /// <summary>All dimensions are in metres. The total margin applies once per axis.</summary>
    public sealed class BayShortfall
    {
        public double MinimumLength { get; }
        public double MinimumWidth { get; }
        public double LengthShortfall { get; }
        public double WidthShortfall { get; }
        public bool Fits { get; }

        private BayShortfall(double length, double width, double truckLength, double truckWidth, double margin)
        {
            MinimumLength = truckLength + margin;
            MinimumWidth = truckWidth + margin;
            if (double.IsInfinity(MinimumLength) || double.IsInfinity(MinimumWidth))
                throw new ArgumentOutOfRangeException(nameof(margin), "Required dimensions must be finite.");

            LengthShortfall = Math.Max(0, MinimumLength - length);
            WidthShortfall = Math.Max(0, MinimumWidth - width);
            Fits = TruckBayFit.Fits(length, width, truckLength, truckWidth, margin);
        }

        /// <exception cref="ArgumentNullException">A measurement is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Invalid or unrepresentable measurement.</exception>
        public static BayShortfall Calculate(double? bayLength, double? bayWidth,
            double? truckLength, double? truckWidth, double? margin)
        {
            return new BayShortfall(
                Measurement(bayLength, nameof(bayLength)),
                Measurement(bayWidth, nameof(bayWidth)),
                Measurement(truckLength, nameof(truckLength)),
                Measurement(truckWidth, nameof(truckWidth)),
                Measurement(margin, nameof(margin), allowZero: true));
        }

        private static double Measurement(double? input, string name, bool allowZero = false)
        {
            double value = input ?? throw new ArgumentNullException(name);
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || (!allowZero && value == 0))
                throw new ArgumentOutOfRangeException(name);
            return value;
        }
    }
}
