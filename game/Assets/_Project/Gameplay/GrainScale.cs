using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GrainScale
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoMatch, Found }

        public readonly struct Scale
        {
            public readonly string Id;
            public readonly bool IsOpen;
            public readonly long DeckMm;
            public readonly long MaxGrossKg;
            public readonly long RoadDistanceM;

            public Scale(string id, bool isOpen, long deckMm, long maxGrossKg, long roadDistanceM)
            {
                Id = id;
                IsOpen = isOpen;
                DeckMm = deckMm;
                MaxGrossKg = maxGrossKg;
                RoadDistanceM = roadDistanceM;
            }
        }

        // The caller supplies current opening status and totals in the same units as the limits.
        public static (Outcome Status, Scale? Selected) Choose(
            CargoFit.Feature? declared, long lengthMm, long grossKg, IReadOnlyList<Scale> scales)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return (Outcome.Unknown, null);
            if (fit.Status == CargoFit.Verdict.Incompatible) return (Outcome.Incompatible, null);
            if (lengthMm <= 0 || grossKg <= 0 || scales == null)
                return (Outcome.InvalidInput, null);

            Scale? best = null;
            for (int i = 0; i < scales.Count; i++)
            {
                var scale = scales[i];
                if (string.IsNullOrWhiteSpace(scale.Id) || scale.RoadDistanceM < 0 ||
                    scale.DeckMm <= 0 || scale.MaxGrossKg <= 0)
                    return (Outcome.InvalidInput, null);

                if (!scale.IsOpen || scale.DeckMm < lengthMm || scale.MaxGrossKg < grossKg)
                    continue;

                if (!best.HasValue || scale.RoadDistanceM < best.Value.RoadDistanceM ||
                    (scale.RoadDistanceM == best.Value.RoadDistanceM &&
                     string.CompareOrdinal(scale.Id, best.Value.Id) < 0))
                    best = scale;
            }

            return (best.HasValue ? Outcome.Found : Outcome.NoMatch, best);
        }
    }
}
