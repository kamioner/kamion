using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class IcefishBaitLotOrder
    {
        public sealed class Result
        {
            public IReadOnlyList<(string StationId, string LotId)> Issues { get; }
            public IReadOnlyList<string> Unfulfilled { get; }

            internal Result(List<(string, string)> issues, List<string> unfulfilled)
            {
                Issues = issues.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        // One request per station. An empty lot is valid, an empty request is not.
        public static (CargoFit.Verdict Status, Result Order) Allocate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string LotId, string Kind, int CaliberMm, int Count)> lots,
            IReadOnlyList<(string StationId, string Kind, int CaliberMm, int Count)> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var remaining = new int[lots.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                if (string.IsNullOrWhiteSpace(lot.LotId) || !ids.Add(lot.LotId) ||
                    string.IsNullOrWhiteSpace(lot.Kind) || lot.CaliberMm <= 0 || lot.Count < 0)
                    throw new ArgumentException("Invalid or duplicate lot.", nameof(lots));
                remaining[i] = lot.Count;
            }

            ids.Clear();
            var issues = new List<(string, string)>();
            var unfulfilled = new List<string>();
            foreach (var request in requests)
            {
                if (string.IsNullOrWhiteSpace(request.StationId) || !ids.Add(request.StationId) ||
                    string.IsNullOrWhiteSpace(request.Kind) || request.CaliberMm <= 0 || request.Count <= 0)
                    throw new ArgumentException("Invalid or duplicate request.", nameof(requests));

                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    var lot = lots[i];
                    if (lot.Kind != request.Kind || lot.CaliberMm != request.CaliberMm ||
                        remaining[i] < request.Count) continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] &&
                         string.CompareOrdinal(lot.LotId, lots[best].LotId) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfulfilled.Add(request.StationId);
                    continue;
                }

                remaining[best] = checked(remaining[best] - request.Count);
                issues.Add((request.StationId, lots[best].LotId));
            }
            return (status, new Result(issues, unfulfilled));
        }
    }
}
