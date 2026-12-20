using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DartsBoardLotOrder
    {
        public readonly struct Lot
        {
            public readonly string Id, Wire, Series;
            public readonly int Count;

            public Lot(string id, string wire, string series, int count)
            {
                Id = id;
                Wire = wire;
                Series = series;
                Count = count;
            }
        }

        public readonly struct Request
        {
            public readonly string StationId, Wire, Series;
            public readonly int Count;

            public Request(string stationId, string wire, string series, int count)
            {
                StationId = stationId;
                Wire = wire;
                Series = series;
                Count = count;
            }
        }

        // One entry per request in arrival order. Null LotId means unfulfilled.
        // Invalid data throws ArgumentException only after pallet compatibility is confirmed.
        public static (CargoFit.Verdict Status, IReadOnlyList<(string StationId, string LotId)> Orders)
            Allocate(CargoFit.Feature? declared, IReadOnlyList<Lot> lots, IReadOnlyList<Request> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new int[lots.Count];
            for (int i = 0; i < lots.Count; i++)
            {
                Lot lot = lots[i];
                Validate(ids, lot.Id, lot.Wire, lot.Series, lot.Count, nameof(lots));
                remaining[i] = lot.Count;
            }

            ids.Clear();
            var orders = new (string StationId, string LotId)[requests.Count];
            for (int i = 0; i < requests.Count; i++)
            {
                Request request = requests[i];
                Validate(ids, request.StationId, request.Wire, request.Series, request.Count, nameof(requests));
                int best = -1;
                for (int j = 0; j < lots.Count; j++)
                {
                    if (remaining[j] < request.Count || lots[j].Wire != request.Wire ||
                        lots[j].Series != request.Series) continue;

                    if (best < 0 || remaining[j] < remaining[best] ||
                        (remaining[j] == remaining[best] && string.CompareOrdinal(lots[j].Id, lots[best].Id) < 0))
                        best = j;
                }

                if (best >= 0) remaining[best] = checked(remaining[best] - request.Count);
                orders[i] = (request.StationId, best < 0 ? null : lots[best].Id);
            }
            return (status, Array.AsReadOnly(orders));
        }

        private static void Validate(HashSet<string> ids, string id, string wire, string series,
            int count, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(wire) ||
                string.IsNullOrWhiteSpace(series) || count <= 0 || !ids.Add(id))
                throw new ArgumentException("Expected a unique ID, wire type, series and positive count.", parameter);
        }
    }
}
