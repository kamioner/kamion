using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FoldCratePickupLimit
    {
        public readonly struct Bundle
        {
            public readonly string Id;
            public readonly long MassG;

            public Bundle(string id, long massG) => (Id, MassG) = (id, massG);
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long DeliveredG;
            public readonly IReadOnlyList<Bundle> Offers;

            public Stop(string id, long deliveredG, IReadOnlyList<Bundle> offers)
                => (Id, DeliveredG, Offers) = (id, deliveredG, offers);
        }

        public readonly struct Receipt
        {
            public readonly string StopId;
            public readonly long LoadG;
            public readonly long PickedUpG;
            public readonly IReadOnlyList<string> LeftIds;

            internal Receipt(string id, long loadG, long pickedUpG, List<string> left)
                => (StopId, LoadG, PickedUpG, LeftIds) = (id, loadG, pickedUpG, left.AsReadOnly());
        }

        public enum Status { Blocked, InvalidData, Infeasible, Completed }

        public static (CargoFit.Verdict Fit, Status State, IReadOnlyList<Receipt> Receipts) Plan(
            CargoFit.Feature? declared, long capacityG, long initialFullG, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Status.Blocked, null);
            if (capacityG <= 0 || initialFullG < 0 || stops == null || !ValidStops(stops))
                return (fit, Status.InvalidData, null);
            if (initialFullG > capacityG)
                return (fit, Status.Infeasible, null);

            long fullG = initialFullG;
            long loadG = initialFullG;
            var receipts = new List<Receipt>();
            foreach (var stop in stops)
            {
                // Returned empties cannot satisfy a later delivery of full crates.
                if (stop.DeliveredG > fullG)
                    return (fit, Status.Infeasible, null);
                fullG -= stop.DeliveredG;
                loadG -= stop.DeliveredG;
                long afterUnloadG = loadG;
                var left = new List<string>();
                foreach (var offer in stop.Offers)
                {
                    // Compare with remaining capacity before adding, even at Int64.MaxValue.
                    if (left.Count == 0 && offer.MassG <= capacityG - loadG)
                        loadG += offer.MassG;
                    else
                        left.Add(offer.Id);
                }
                receipts.Add(new Receipt(stop.Id, loadG, loadG - afterUnloadG, left));
            }
            return (fit, Status.Completed, receipts.AsReadOnly());
        }

        private static bool ValidStops(IReadOnlyList<Stop> stops)
        {
            var stopIds = new HashSet<string>(StringComparer.Ordinal);
            var bundleIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var stop in stops)
            {
                if (string.IsNullOrWhiteSpace(stop.Id) || !stopIds.Add(stop.Id) ||
                    stop.DeliveredG < 0 || stop.Offers == null)
                    return false;
                foreach (var offer in stop.Offers)
                    if (string.IsNullOrWhiteSpace(offer.Id) || !bundleIds.Add(offer.Id) || offer.MassG <= 0)
                        return false;
            }
            return true;
        }
    }
}
