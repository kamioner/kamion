namespace Game.Gameplay
{
    public static class GlassArtBorder
    {
        public readonly struct Measurement
        {
            public readonly long HorizontalClearanceMm;
            public readonly long VerticalClearanceMm;
            public bool Fits => HorizontalClearanceMm >= 0 && VerticalClearanceMm >= 0;

            internal Measurement(long horizontalMm, long verticalMm)
            {
                HorizontalClearanceMm = horizontalMm;
                VerticalClearanceMm = verticalMm;
            }
        }

        // A compatible declaration with no measurement means invalid dimensions.
        public static (CargoFit.Verdict Status, Measurement? Result) Check(
            CargoFit.Feature? declared,
            (int Width, int Height) paneMm,
            (int Left, int Right, int Top, int Bottom) borderMm,
            (int Width, int Height) openingMm)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (paneMm.Width <= 0 || paneMm.Height <= 0 ||
                openingMm.Width <= 0 || openingMm.Height <= 0 ||
                borderMm.Left < 0 || borderMm.Right < 0 ||
                borderMm.Top < 0 || borderMm.Bottom < 0)
                return (status, null);

            long width = (long)paneMm.Width + borderMm.Left + borderMm.Right;
            long height = (long)paneMm.Height + borderMm.Top + borderMm.Bottom;
            return (status, new Measurement(openingMm.Width - width, openingMm.Height - height));
        }
    }
}
