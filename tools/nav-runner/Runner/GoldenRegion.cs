using System;

namespace NavRunner
{
    static class GoldenRegion
    {
        public static void RequireMatch(string goldenRegion, string graphRegion)
        {
            if (string.IsNullOrWhiteSpace(goldenRegion))
                throw new FormatException("Golden file must contain a non-empty string 'region'.");
            if (!string.Equals(goldenRegion, graphRegion, StringComparison.Ordinal))
                throw new FormatException($"Golden region '{goldenRegion}' does not match KRTG region '{graphRegion}'.");
        }
    }
}
