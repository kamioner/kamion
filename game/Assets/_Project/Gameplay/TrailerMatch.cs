using System;

namespace Game.Gameplay
{
    /// <summary>Readiness for the current assignment using the latest FifthWheel.Coupled value.</summary>
    public static class TrailerMatch
    {
        public static bool IsReady(string requiredId, string observedId, bool coupled) =>
            coupled && !string.IsNullOrWhiteSpace(requiredId)
                    && string.Equals(requiredId, observedId, StringComparison.Ordinal);
    }
}
