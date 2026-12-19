using System;

namespace Game.Gameplay
{
    public static class BalloonMeetMats
    {
        public readonly struct Layout
        {
            public readonly bool Rotated;
            public readonly int Columns;
            public readonly int Rows;
            public readonly long Required;
            public readonly long Shortage;

            internal Layout(bool rotated, int columns, int rows, long available)
            {
                Rotated = rotated;
                Columns = columns;
                Rows = rows;
                Required = (long)columns * rows;
                Shortage = Math.Max(0L, Required - available);
            }
        }

        // A missing layout means the pallet course was blocked. A shortage keeps the layout.
        public static (CargoFit.Verdict Status, Layout? Plan) PlanDelivery(
            CargoFit.Feature? declared, int siteWidthMm, int siteLengthMm,
            int matWidthMm, int matLengthMm, long available)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (siteWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(siteWidthMm));
            if (siteLengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(siteLengthMm));
            if (matWidthMm <= 0) throw new ArgumentOutOfRangeException(nameof(matWidthMm));
            if (matLengthMm <= 0) throw new ArgumentOutOfRangeException(nameof(matLengthMm));
            if (available < 0) throw new ArgumentOutOfRangeException(nameof(available));

            var straight = new Layout(false, Count(siteWidthMm, matWidthMm),
                Count(siteLengthMm, matLengthMm), available);
            var rotated = new Layout(true, Count(siteWidthMm, matLengthMm),
                Count(siteLengthMm, matWidthMm), available);
            return (fit.Status, rotated.Required < straight.Required ? rotated : straight);
        }

        // Positive int sides keep each count in int and their product in long.
        private static int Count(int span, int side) => 1 + (span - 1) / side;
    }
}
