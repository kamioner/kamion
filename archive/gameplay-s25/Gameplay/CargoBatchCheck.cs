using System.Collections.Generic;
using static Game.Gameplay.CargoFit;

namespace Game.Gameplay
{
    public static class CargoBatchCheck
    {
        // Unknown preserves confirmed gaps. Indices are zero-based, gaps follow first occurrence.
        public static (Verdict Status, Feature KnownRequired, IReadOnlyList<Feature> Missing,
            IReadOnlyList<int> UnknownIndices) Check(IReadOnlyList<Feature?> batches, Feature? declared)
        {
            var missing = new List<Feature>();
            var unknown = new List<int>();
            Feature required = Feature.None;
            Feature seen = Feature.None;

            for (int i = 0; i < (batches?.Count ?? 0); i++)
            {
                Feature? batch = batches[i];
                var fit = CargoFit.Check(batch, declared);
                if (fit.Status == Verdict.Unknown)
                {
                    unknown.Add(i);
                    // An unavailable vehicle declaration need not invalidate the cargo data.
                    if (CargoFit.Check(batch, batch).Status == Verdict.Unknown) continue;
                }

                required |= batch.Value;
                foreach (Feature feature in fit.Missing)
                {
                    if ((seen & feature) != Feature.None) continue;
                    seen |= feature;
                    missing.Add(feature);
                }
            }

            var status = batches == null || unknown.Count > 0
                ? Verdict.Unknown
                : CargoFit.Check(required, declared).Status;
            return (status, required, missing.AsReadOnly(), unknown.AsReadOnly());
        }
    }
}
