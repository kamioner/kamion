using System;

namespace Game.Gameplay
{
    /// <summary>Possible empty mileage percentages over all measured kilometres.</summary>
    public readonly struct EmptyShareBounds
    {
        public double LowerPercent { get; }
        public double UpperPercent { get; }

        EmptyShareBounds(double lowerPercent, double upperPercent)
        {
            LowerPercent = lowerPercent;
            UpperPercent = upperPercent;
        }

        /// <summary>Returns null when there is no usable measured distance.</summary>
        public static EmptyShareBounds? Calculate(EmptyMileage mileage)
        {
            if (mileage == null) throw new ArgumentNullException(nameof(mileage));

            double empty = mileage.EmptyKm;
            double possibleEmpty = empty + mileage.UnresolvedKm;
            double total = possibleEmpty + mileage.LoadedKm;
            if (total == 0 || double.IsInfinity(total)) return null;

            return new EmptyShareBounds(empty / total * 100, possibleEmpty / total * 100);
        }
    }
}
