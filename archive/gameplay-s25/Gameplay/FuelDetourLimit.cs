using System;

namespace Game.Gameplay
{
    public readonly struct FuelDetourLimit
    {
        public (double AddedLitres, double FinalLitres) Volume { get; }
        public decimal? CostPln { get; }
        public double DetourLitres { get; }
        public double DeficitLitres { get; }
        public bool BasePlanCovered => DeficitLitres == 0;

        private FuelDetourLimit((double AddedLitres, double FinalLitres) volume,
            decimal? costPln, double balance)
        {
            Volume = volume;
            CostPln = costPln;
            DetourLitres = Math.Max(0, balance);
            DeficitLitres = Math.Max(0, -balance);
        }

        /// <summary>Missing price leaves the refuelling cost unknown without affecting the limit.</summary>
        public static FuelDetourLimit Calculate(double capacityLitres, double currentLitres,
            double requestedLitres, double routeLitres, double reserveLitres, decimal? pricePlnPerLitre)
        {
            Validate(capacityLitres, nameof(capacityLitres));
            Validate(currentLitres, nameof(currentLitres));
            Validate(requestedLitres, nameof(requestedLitres));
            Validate(routeLitres, nameof(routeLitres));
            Validate(reserveLitres, nameof(reserveLitres));
            if (currentLitres > capacityLitres)
                throw new ArgumentOutOfRangeException(nameof(currentLitres));
            if (pricePlnPerLitre < 0)
                throw new ArgumentOutOfRangeException(nameof(pricePlnPerLitre));

            var volume = RefuelVolume.Calculate(capacityLitres, currentLitres, requestedLitres);
            var quote = FuelQuote.Calculate(capacityLitres, currentLitres, requestedLitres, pricePlnPerLitre);
            double balance = volume.FinalLitres - routeLitres - reserveLitres;
            if (double.IsInfinity(balance))
                throw new OverflowException();

            return new FuelDetourLimit(volume, quote?.CostPln, balance);
        }

        private static void Validate(double litres, string name)
        {
            if (litres < 0 || double.IsNaN(litres) || double.IsInfinity(litres))
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
