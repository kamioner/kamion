using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakDrain
    {
        public readonly struct Boat
        {
            public readonly string Id;
            public readonly long ArrivalMinute;
            public readonly long DrainMinutes;

            public Boat(string id, long arrivalMinute, long drainMinutes)
            {
                Id = id;
                ArrivalMinute = arrivalMinute;
                DrainMinutes = drainMinutes;
            }
        }

        public readonly struct Service
        {
            public readonly string BoatId;
            public readonly string StationId;
            public readonly long StartMinute;
            public readonly long EndMinute;

            internal Service(string boatId, string stationId, long start, long end)
            {
                BoatId = boatId;
                StationId = stationId;
                StartMinute = start;
                EndMinute = end;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, NoStation, Planned }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Verdict;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Service> Services;
            public readonly long? ReadyMinute;

            internal Result(CargoFit.Verdict verdict, Outcome status,
                Service[] services = null, long? readyMinute = null)
            {
                Verdict = verdict;
                Status = status;
                Services = Array.AsReadOnly(services ?? Array.Empty<Service>());
                ReadyMinute = readyMinute;
            }
        }

        // All stations start free at minute zero. An empty batch is ready at zero.
        public static Result Plan(CargoFit.Feature? declared, IReadOnlyList<Boat> boats,
            IReadOnlyList<string> stationIds)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return new Result(verdict, Outcome.CargoBlocked);

            var invalid = new Result(verdict, Outcome.InvalidData);
            if (boats == null || stationIds == null) return invalid;

            var stations = new SortedSet<(long Free, string Id)>(
                Comparer<(long Free, string Id)>.Create((a, b) =>
                    a.Free != b.Free ? a.Free.CompareTo(b.Free) : string.CompareOrdinal(a.Id, b.Id)));
            foreach (string id in stationIds)
                if (string.IsNullOrWhiteSpace(id) || !stations.Add((0, id))) return invalid;

            var queue = new Boat[boats.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < queue.Length; i++)
            {
                Boat boat = boats[i];
                if (string.IsNullOrWhiteSpace(boat.Id) || !ids.Add(boat.Id) ||
                    boat.ArrivalMinute < 0 || boat.DrainMinutes <= 0 ||
                    boat.ArrivalMinute > long.MaxValue - boat.DrainMinutes)
                    return invalid;
                queue[i] = boat;
            }
            if (queue.Length != 0 && stations.Count == 0)
                return new Result(verdict, Outcome.NoStation);

            Array.Sort(queue, (a, b) => a.ArrivalMinute != b.ArrivalMinute
                ? a.ArrivalMinute.CompareTo(b.ArrivalMinute) : string.CompareOrdinal(a.Id, b.Id));

            long ready = 0;
            var services = new Service[queue.Length];
            for (int i = 0; i < queue.Length; i++)
            {
                Boat boat = queue[i];
                var station = stations.Min;
                long start = Math.Max(boat.ArrivalMinute, station.Free);
                if (start > long.MaxValue - boat.DrainMinutes) return invalid;
                long end = start + boat.DrainMinutes;
                services[i] = new Service(boat.Id, station.Id, start, end);
                ready = Math.Max(ready, end);
                stations.Remove(station);
                stations.Add((end, station.Id)); // [start, end)
            }
            return new Result(verdict, Outcome.Planned, services, ready);
        }
    }
}
