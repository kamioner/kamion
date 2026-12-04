using System;

namespace NavRunner
{
    public static class GoldenCost
    {
        // On the pinned KRTG, G22 has the largest existing drift (1.06705 s).
        public const double ToleranceSeconds = 1.1;

        public static bool Matches(double expectedSeconds, double actualSeconds) =>
            expectedSeconds >= 0 && actualSeconds >= 0 &&
            Math.Abs(actualSeconds - expectedSeconds) <= ToleranceSeconds;
    }
}
