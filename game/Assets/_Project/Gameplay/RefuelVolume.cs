namespace Game.Gameplay
{
    public static class RefuelVolume
    {
        /// <summary>Volumes in litres. The caller supplies a tank level between zero and capacity.</summary>
        public static (double AddedLitres, double FinalLitres) Calculate(
            double capacityLitres, double currentLitres, double requestedLitres)
        {
            double available = capacityLitres - currentLitres;
            if (requestedLitres <= 0 || available <= 0)
                return (0, currentLitres);

            if (requestedLitres >= available)
                return (available, capacityLitres);

            return (requestedLitres, currentLitres + requestedLitres);
        }
    }
}
