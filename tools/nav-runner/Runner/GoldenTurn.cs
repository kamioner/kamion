using System;

namespace NavRunner
{
    public static class GoldenTurn
    {
        public static bool Matches(double expectedDeg, double actualDeg, double toleranceDeg) =>
            Math.Abs(actualDeg - expectedDeg) <= toleranceDeg;
    }
}
