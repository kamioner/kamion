using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneOpeningFee
    {
        public sealed class Contract
        {
            public string VenueId;
            public IReadOnlyList<string> RequiredLanes;
            public long OpeningMinute;
            public long FeeGrosze;
        }

        public sealed class Receipt
        {
            public string VenueId;
            public string LaneId;
            public long Minute;
            public bool Accepted;
        }

        public sealed class VenueResult
        {
            public string VenueId { get; internal set; }
            public long? ReadyMinute { get; internal set; }
            public IReadOnlyList<string> MissingLanes { get; internal set; }
            public long FeeGrosze { get; internal set; }
        }

        public sealed class Settlement
        {
            public IReadOnlyList<VenueResult> Venues { get; internal set; }
            public long TotalGrosze { get; internal set; }
        }

        // Times are absolute simulation minutes. Invalid definitions/references throw
        // ArgumentException; incomplete or late deliveries yield a zero fee.
        public static (CargoFit.Verdict Status, Settlement Result) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Contract> contracts, IReadOnlyList<Receipt> receipts)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (contracts == null) throw new ArgumentNullException(nameof(contracts));
            if (receipts == null) throw new ArgumentNullException(nameof(receipts));

            var first = new Dictionary<string, Dictionary<string, long?>>(StringComparer.Ordinal);
            foreach (var contract in contracts)
            {
                if (contract == null || string.IsNullOrWhiteSpace(contract.VenueId) ||
                    contract.OpeningMinute < 0 || contract.FeeGrosze < 0 ||
                    contract.RequiredLanes == null || contract.RequiredLanes.Count == 0)
                    throw new ArgumentException("Invalid opening contract.", nameof(contracts));

                var lanes = new Dictionary<string, long?>(StringComparer.Ordinal);
                first.Add(contract.VenueId, lanes);
                foreach (string id in contract.RequiredLanes)
                {
                    if (string.IsNullOrWhiteSpace(id))
                        throw new ArgumentException("Missing lane ID.", nameof(contracts));
                    lanes.Add(id, null);
                }
            }

            foreach (var receipt in receipts)
            {
                if (receipt == null || receipt.Minute < 0 ||
                    string.IsNullOrWhiteSpace(receipt.VenueId) || string.IsNullOrWhiteSpace(receipt.LaneId) ||
                    !first.TryGetValue(receipt.VenueId, out var lanes) ||
                    !lanes.TryGetValue(receipt.LaneId, out var previous))
                    throw new ArgumentException("Invalid lane receipt.", nameof(receipts));

                if (receipt.Accepted && (!previous.HasValue || receipt.Minute < previous.Value))
                    lanes[receipt.LaneId] = receipt.Minute;
            }

            var venues = new List<VenueResult>();
            long total = 0;
            foreach (var contract in contracts)
            {
                var missing = new List<string>();
                long latest = 0;
                foreach (string id in contract.RequiredLanes)
                {
                    long? minute = first[contract.VenueId][id];
                    if (minute.HasValue) latest = Math.Max(latest, minute.Value);
                    else missing.Add(id);
                }

                bool complete = missing.Count == 0;
                long fee = complete && latest <= contract.OpeningMinute ? contract.FeeGrosze : 0;
                total = checked(total + fee);
                venues.Add(new VenueResult
                {
                    VenueId = contract.VenueId,
                    ReadyMinute = complete ? latest : (long?)null,
                    MissingLanes = missing.AsReadOnly(),
                    FeeGrosze = fee
                });
            }

            return (status, new Settlement { Venues = venues.AsReadOnly(), TotalGrosze = total });
        }
    }
}
