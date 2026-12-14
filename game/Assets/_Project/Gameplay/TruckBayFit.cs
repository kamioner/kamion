namespace Game.Gameplay
{
    public static class TruckBayFit
    {
        // Metres. The margin is the total extra space required on each axis.
        public static bool Fits(double bayLength, double bayWidth, double truckLength,
            double truckWidth, double margin)
        {
            return margin >= 0 && truckLength > 0 && truckWidth > 0
                && bayLength <= double.MaxValue && bayWidth <= double.MaxValue
                && bayLength >= truckLength + margin && bayWidth >= truckWidth + margin;
        }
    }
}
