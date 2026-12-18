namespace Game.Gameplay
{
    public static class GlassArtFace
    {
        public enum Side { Unknown, Front, Back }
        // Clockwise order is used to calculate the rotation.
        public enum Direction { Unknown, North, East, South, West }
        public enum Outcome { InvalidData, Aligned, Rotate, OppositeSide }

        public static (CargoFit.Verdict Fit, Outcome? Status, int? ClockwiseQuarterTurns) Check(
            CargoFit.Feature? declared, Side actualSide, Direction actualTop,
            Side designSide, Direction designTop)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (!ValidSide(actualSide) || !ValidSide(designSide) ||
                !ValidDirection(actualTop) || !ValidDirection(designTop))
                return (fit, Outcome.InvalidData, null);

            if (actualSide != designSide)
                return (fit, Outcome.OppositeSide, null);

            int turns = ((int)designTop - (int)actualTop + 4) % 4;
            return (fit, turns == 0 ? Outcome.Aligned : Outcome.Rotate, turns);
        }

        private static bool ValidSide(Side side) => side == Side.Front || side == Side.Back;

        private static bool ValidDirection(Direction top) =>
            top >= Direction.North && top <= Direction.West;
    }
}
