using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArcheryFaceLotOrder
    {
        public sealed class Result
        {
            public IReadOnlyList<(string StationId, string LotId)> Issued { get; }
            public IReadOnlyList<string> Unfulfilled { get; }

            internal Result(List<(string, string)> issued, List<string> unfulfilled)
            {
                Issued = issued.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Status, Result Order) Allocate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string LotId, string Format, string Scoring, int Stock)> lots,
            IReadOnlyList<(string StationId, string Format, string Scoring, int Count)> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var remaining = new int[lots.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                Validate(ids, lot.LotId, lot.Format, lot.Scoring, nameof(lots));
                if (lot.Stock < 0) throw new ArgumentOutOfRangeException(nameof(lots));
                remaining[i] = lot.Stock;
            }

            ids.Clear();
            var issued = new List<(string, string)>();
            var unfulfilled = new List<string>();
            foreach (var request in requests)
            {
                Validate(ids, request.StationId, request.Format, request.Scoring, nameof(requests));
                if (request.Count <= 0) throw new ArgumentOutOfRangeException(nameof(requests));

                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    var lot = lots[i];
                    if (lot.Format != request.Format || lot.Scoring != request.Scoring ||
                        remaining[i] < request.Count)
                        continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] &&
                         string.CompareOrdinal(lot.LotId, lots[best].LotId) < 0))
                        best = i;
                }

                if (best < 0)
                    unfulfilled.Add(request.StationId);
                else
                {
                    remaining[best] = checked(remaining[best] - request.Count);
                    issued.Add((request.StationId, lots[best].LotId));
                }
            }
            return (status, new Result(issued, unfulfilled));
        }

        private static void Validate(HashSet<string> ids, string id, string format,
            string scoring, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(format) ||
                string.IsNullOrWhiteSpace(scoring))
                throw new ArgumentException("ID, format and scoring are required.", parameter);
            if (!ids.Add(id))
                throw new ArgumentException("Duplicate ID: " + id, parameter);
        }
    }
}
