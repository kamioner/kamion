using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BirdingNestBoxLots
    {
        public readonly struct Lot
        {
            public readonly string Id, BoxType;
            public readonly int EntranceMm, Count;

            public Lot(string id, string boxType, int entranceMm, int count)
            {
                Id = id;
                BoxType = boxType;
                EntranceMm = entranceMm;
                Count = count;
            }
        }

        public readonly struct Request
        {
            public readonly string StationId, BoxType;
            public readonly int EntranceMm, Count;

            public Request(string stationId, string boxType, int entranceMm, int count)
            {
                StationId = stationId;
                BoxType = boxType;
                EntranceMm = entranceMm;
                Count = count;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string StationId, string LotId)> Issued { get; }
            public IReadOnlyList<Request> Unfulfilled { get; }

            internal Result(List<(string, string)> issued, List<Request> unfulfilled)
            {
                Issued = issued.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Result Allocation) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Lot> lots, IReadOnlyList<Request> requests)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var remaining = new int[lots.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                Validate(ids, lot.Id, lot.BoxType, lot.EntranceMm, lot.Count, nameof(lots));
                remaining[i] = lot.Count;
            }

            ids.Clear();
            var issued = new List<(string, string)>();
            var unfulfilled = new List<Request>();
            foreach (var request in requests)
            {
                Validate(ids, request.StationId, request.BoxType, request.EntranceMm,
                    request.Count, nameof(requests));
                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    var lot = lots[i];
                    if (lot.BoxType != request.BoxType || lot.EntranceMm != request.EntranceMm ||
                        remaining[i] < request.Count)
                        continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] && string.CompareOrdinal(lot.Id, lots[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfulfilled.Add(request);
                    continue;
                }

                // Only debit a single lot after finding a complete match.
                remaining[best] = checked(remaining[best] - request.Count);
                issued.Add((request.StationId, lots[best].Id));
            }
            return (fit.Status, new Result(issued, unfulfilled));
        }

        private static void Validate(HashSet<string> ids, string id, string boxType,
            int entranceMm, int count, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                throw new ArgumentException("Expected a unique nonblank ID.", parameter);
            if (string.IsNullOrWhiteSpace(boxType))
                throw new ArgumentException("Missing box type.", parameter);
            if (entranceMm <= 0 || count <= 0)
                throw new ArgumentOutOfRangeException(parameter, "Entrance and count must be positive.");
        }
    }
}
