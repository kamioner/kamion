using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GelatoLots
    {
        public enum Outcome { Blocked, InvalidData, Shortage, Ready }

        public readonly struct Lot
        {
            public readonly string Id;
            public readonly string FlavorId;
            public readonly int Cartons;
            public readonly long ExpiryMinute;

            public Lot(string id, string flavorId, int cartons, long expiryMinute)
            {
                Id = id;
                FlavorId = flavorId;
                Cartons = cartons;
                ExpiryMinute = expiryMinute;
            }
        }

        public readonly struct Pick
        {
            public readonly string LotId;
            public readonly int Cartons;

            internal Pick(string lotId, int cartons)
            {
                LotId = lotId;
                Cartons = cartons;
            }
        }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public int MissingCartons { get; }
            public IReadOnlyList<Pick> Picks { get; }

            internal Result(CargoFit.Verdict fit, Outcome status, int missing = 0,
                IReadOnlyList<Pick> picks = null)
            {
                Fit = fit;
                Status = status;
                MissingCartons = missing;
                Picks = picks ?? Array.Empty<Pick>();
            }
        }

        public static Result Select(IReadOnlyList<Lot> lots, string flavorId, int requestedCartons,
            long deliveryMinute, long reserveMinutes, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.Blocked);

            if (lots == null || !ValidId(flavorId) || requestedCartons <= 0 ||
                deliveryMinute < 0 || reserveMinutes < 0 || reserveMinutes > long.MaxValue - deliveryMinute)
                return new Result(fit, Outcome.InvalidData);

            long threshold = deliveryMinute + reserveMinutes;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var eligible = new List<Lot>();
            int missing = requestedCartons;
            foreach (var lot in lots)
            {
                if (!ValidId(lot.Id) || !ValidId(lot.FlavorId) || !ids.Add(lot.Id) ||
                    lot.Cartons < 0 || lot.ExpiryMinute < 0)
                    return new Result(fit, Outcome.InvalidData);

                // Expiry is exclusive even when the requested reserve is zero.
                if (lot.FlavorId != flavorId || lot.Cartons == 0 ||
                    lot.ExpiryMinute <= deliveryMinute || lot.ExpiryMinute < threshold)
                    continue;

                eligible.Add(lot);
                missing -= Math.Min(missing, lot.Cartons);
            }

            if (missing > 0)
                return new Result(fit, Outcome.Shortage, missing);

            eligible.Sort((left, right) =>
            {
                int order = left.ExpiryMinute.CompareTo(right.ExpiryMinute);
                return order != 0 ? order : string.CompareOrdinal(left.Id, right.Id);
            });

            var picks = new List<Pick>();
            int remaining = requestedCartons;
            foreach (var lot in eligible)
            {
                int take = Math.Min(remaining, lot.Cartons);
                picks.Add(new Pick(lot.Id, take));
                remaining -= take;
                if (remaining == 0) break;
            }
            return new Result(fit, Outcome.Ready, picks: picks.AsReadOnly());
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim() && id.IndexOf('\0') < 0;
    }
}
