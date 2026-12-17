using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NurseryRedirect
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Selected }

        // One offer per accepted species. Times are simulation minutes from the same epoch.
        public readonly struct Offer
        {
            public readonly string PointId;
            public readonly string SpeciesId;
            public readonly long FreePlaces;
            public readonly long ArrivalMinute;
            public readonly long ClosingMinute;
            public readonly long ExtraMeters;

            public Offer(string pointId, string speciesId, long freePlaces,
                long arrivalMinute, long closingMinute, long extraMeters)
            {
                PointId = pointId;
                SpeciesId = speciesId;
                FreePlaces = freePlaces;
                ArrivalMinute = arrivalMinute;
                ClosingMinute = closingMinute;
                ExtraMeters = extraMeters;
            }
        }

        public static (Outcome Status, string PointId, long? ExtraMeters) Select(
            CargoFit.Feature? declared, string speciesId, long refusedPlaces, IReadOnlyList<Offer> offers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null, null);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Outcome.Incompatible, null, null);

            if (string.IsNullOrWhiteSpace(speciesId) || refusedPlaces <= 0 || offers == null)
                return (Outcome.InvalidInput, null, null);

            Offer best = default;
            for (int i = 0; i < offers.Count; i++)
            {
                var offer = offers[i];
                if (string.IsNullOrWhiteSpace(offer.PointId) || string.IsNullOrWhiteSpace(offer.SpeciesId)
                    || offer.FreePlaces < 0 || offer.ArrivalMinute < 0 || offer.ClosingMinute < 0
                    || offer.ExtraMeters < 0)
                    return (Outcome.InvalidInput, null, null);

                if (offer.SpeciesId != speciesId || offer.FreePlaces < refusedPlaces
                    || offer.ArrivalMinute >= offer.ClosingMinute)
                    continue;

                if (best.PointId == null || offer.ExtraMeters < best.ExtraMeters
                    || (offer.ExtraMeters == best.ExtraMeters
                        && string.CompareOrdinal(offer.PointId, best.PointId) < 0))
                    best = offer;
            }

            if (best.PointId == null)
                return (Outcome.NoSolution, null, null);
            return (Outcome.Selected, best.PointId, best.ExtraMeters);
        }
    }
}
