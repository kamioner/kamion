using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BulkLoaderQueue
    {
        public readonly struct Station
        {
            public readonly string Id;
            public readonly long FreeFromSeconds;
            public readonly IReadOnlyList<string> MaterialIds;

            public Station(string id, long freeFromSeconds, IReadOnlyList<string> materialIds)
            {
                Id = id;
                FreeFromSeconds = freeFromSeconds;
                MaterialIds = materialIds;
            }
        }

        public readonly struct Request
        {
            public readonly string Id, MaterialId;
            public readonly long ArrivalSeconds, ServiceSeconds;

            public Request(string id, string materialId, long arrivalSeconds, long serviceSeconds)
            {
                Id = id;
                MaterialId = materialId;
                ArrivalSeconds = arrivalSeconds;
                ServiceSeconds = serviceSeconds;
            }
        }

        public readonly struct Assignment
        {
            public readonly string RequestId, StationId;
            public readonly long StartSeconds, EndSeconds, WaitSeconds;

            internal Assignment(Request request, string stationId, long start)
            {
                RequestId = request.Id;
                StationId = stationId;
                StartSeconds = start;
                EndSeconds = checked(start + request.ServiceSeconds);
                WaitSeconds = start - request.ArrivalSeconds;
            }
        }

        // Jedna deklaracja dla scenariusza. Obie listy zachowują kolejność FIFO.
        public static (CargoFit.Verdict Status, IReadOnlyList<Assignment> Assignments,
            IReadOnlyList<string> UnsupportedIds) Plan(CargoFit.Feature? declared,
            IReadOnlyList<Station> stations, IReadOnlyList<Request> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, Array.Empty<Assignment>(), Array.Empty<string>());

            if (stations == null) throw new ArgumentNullException(nameof(stations));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var ordinal = StringComparer.Ordinal;
            var free = new Dictionary<string, long>(ordinal);
            var byMaterial = new Dictionary<string, List<string>>(ordinal);
            foreach (var station in stations)
            {
                if (string.IsNullOrWhiteSpace(station.Id) || station.FreeFromSeconds < 0 ||
                    station.MaterialIds == null || free.ContainsKey(station.Id))
                    throw new ArgumentException("Niepoprawne lub powtórzone stanowisko.", nameof(stations));
                free.Add(station.Id, station.FreeFromSeconds);
                var seen = new HashSet<string>(ordinal);
                foreach (string material in station.MaterialIds)
                {
                    if (string.IsNullOrWhiteSpace(material) || !seen.Add(material))
                        throw new ArgumentException("Niepoprawny lub powtórzony materiał.", nameof(stations));
                    if (!byMaterial.TryGetValue(material, out var ids))
                        byMaterial.Add(material, ids = new List<string>());
                    ids.Add(station.Id);
                }
            }

            var queue = new List<Request>(requests);
            var requestIds = new HashSet<string>(ordinal);
            foreach (var request in queue)
                if (string.IsNullOrWhiteSpace(request.Id) || !requestIds.Add(request.Id) ||
                    string.IsNullOrWhiteSpace(request.MaterialId) || request.ArrivalSeconds < 0 ||
                    request.ServiceSeconds <= 0)
                    throw new ArgumentException("Niepoprawne lub powtórzone zgłoszenie.", nameof(requests));

            queue.Sort((a, b) =>
            {
                int time = a.ArrivalSeconds.CompareTo(b.ArrivalSeconds);
                return time != 0 ? time : ordinal.Compare(a.Id, b.Id);
            });

            var assignments = new List<Assignment>();
            var unsupported = new List<string>();
            foreach (var request in queue)
            {
                if (!byMaterial.TryGetValue(request.MaterialId, out var candidates))
                {
                    unsupported.Add(request.Id);
                    continue;
                }

                string best = candidates[0];
                long start = Math.Max(request.ArrivalSeconds, free[best]);
                for (int i = 1; i < candidates.Count; i++)
                {
                    string id = candidates[i];
                    long candidate = Math.Max(request.ArrivalSeconds, free[id]);
                    if (candidate < start || (candidate == start && ordinal.Compare(id, best) < 0))
                    {
                        best = id;
                        start = candidate;
                    }
                }

                var assignment = new Assignment(request, best, start);
                assignments.Add(assignment);
                free[best] = assignment.EndSeconds;
            }
            return (status, assignments.AsReadOnly(), unsupported.AsReadOnly());
        }
    }
}
