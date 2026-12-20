using System.Collections.Generic;
using static Game.Gameplay.CargoFit;

namespace Game.Gameplay
{
    public static class CargoFallbackFleet
    {
        // Only eligible trailers contribute unknown IDs. A null replacement means
        // no compatible trailer was confirmed, even if some declarations are unknown.
        public static (string ReplacementId, IReadOnlyList<string> UnknownIds) Select(
            Feature? required, string failedId,
            IReadOnlyList<(string Id, Feature? Features, bool Available)> fleet)
        {
            var unknown = new List<string>();
            string replacement = null;
            int best = int.MaxValue;
            if (fleet == null) return (null, unknown);

            foreach (var trailer in fleet)
            {
                if (!trailer.Available || trailer.Id == failedId ||
                    string.IsNullOrWhiteSpace(trailer.Id)) continue;

                var status = CargoFit.Check(required, trailer.Features).Status;
                if (status == Verdict.Unknown) unknown.Add(trailer.Id);
                if (status != Verdict.Compatible) continue;

                int extra = (int)(trailer.Features.Value & ~required.Value);
                int count = 0;
                for (; extra != 0; extra &= extra - 1) count++;
                if (count >= best) continue;

                best = count;
                replacement = trailer.Id;
            }
            return (replacement, unknown);
        }
    }
}
