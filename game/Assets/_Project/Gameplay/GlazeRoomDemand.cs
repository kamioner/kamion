using System;

namespace Game.Gameplay
{
    public static class GlazeRoomDemand
    {
        private const int Basis = 10_000;

        public readonly struct Demand
        {
            public readonly long Cartons;
            public readonly long SurplusMm2;

            internal Demand(long cartons, long surplusMm2)
            {
                Cartons = cartons;
                SurplusMm2 = surplusMm2;
            }
        }

        // One room per call. Invalid dimensions or reserve throw only after cargo approval.
        public static (CargoFit.Verdict Status, Demand? Result) Calculate(
            CargoFit.Feature? declared, long netMm2, int reserveBasisPoints, long cartonMm2)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (netMm2 <= 0)
                throw new ArgumentOutOfRangeException(nameof(netMm2));
            if (reserveBasisPoints < 0 || reserveBasisPoints > Basis)
                throw new ArgumentOutOfRangeException(nameof(reserveBasisPoints));
            if (cartonMm2 <= 0)
                throw new ArgumentOutOfRangeException(nameof(cartonMm2));

            // Scaled integers fit decimal even at long.MaxValue. Remove the remainder
            // before division so a tiny fraction cannot disappear near a whole carton.
            decimal required = (decimal)netMm2 * (Basis + reserveBasisPoints);
            decimal coverage = (decimal)cartonMm2 * Basis;
            decimal remainder = required % coverage;
            decimal cartons = (required - remainder) / coverage + (remainder == 0 ? 0 : 1);
            decimal surplus = cartons * cartonMm2 - netMm2;
            return (fit.Status, new Demand(checked((long)cartons), checked((long)surplus)));
        }
    }
}
