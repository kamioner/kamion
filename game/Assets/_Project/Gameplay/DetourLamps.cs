using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DetourLamps
    {
        public readonly struct Stock
        {
            public readonly string TypeId;
            public readonly int Count;

            public Stock(string typeId, int count)
            {
                TypeId = typeId;
                Count = count;
            }
        }

        // One snapshot per crew and lamp type, in submission order.
        public readonly struct Request
        {
            public readonly string CrewId, TypeId;
            public readonly int Required, WorkingOnSite;

            public Request(string crewId, string typeId, int required, int workingOnSite)
            {
                CrewId = crewId;
                TypeId = typeId;
                Required = required;
                WorkingOnSite = workingOnSite;
            }
        }

        public readonly struct Allocation
        {
            public readonly Request Request;
            public readonly int Issued, Shortage;

            internal Allocation(Request request, int issued, int shortage)
            {
                Request = request;
                Issued = issued;
                Shortage = shortage;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Allocation> Allocations { get; }
            public IReadOnlyList<Stock> Remaining { get; }

            internal Plan(List<Allocation> allocations, List<Stock> remaining)
            {
                Allocations = allocations.AsReadOnly();
                Remaining = remaining.AsReadOnly();
            }
        }

        static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Expected a non-empty, trimmed ID.", nameof(id));
        }

        // Invalid data throws. Missing stock means zero available, not an invalid request.
        public static (CargoFit.Verdict Status, Plan Result) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Stock> stock, IReadOnlyList<Request> requests)
        {
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var available = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                ValidateId(item.TypeId);
                if (item.Count < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                available.Add(item.TypeId, item.Count);
            }

            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var seen = new HashSet<(string Crew, string Type)>();
            var allocations = new List<Allocation>();
            foreach (var request in requests)
            {
                ValidateId(request.CrewId);
                ValidateId(request.TypeId);
                if (request.Required < 0 || request.WorkingOnSite < 0)
                    throw new ArgumentOutOfRangeException(nameof(requests));
                if (!seen.Add((request.CrewId, request.TypeId)))
                    throw new ArgumentException("Repeated crew and lamp type.", nameof(requests));
                if (status != CargoFit.Verdict.Compatible) continue;

                // No totals across crews. Each difference stays within the input count range.
                int need = Math.Max(0, checked(request.Required - request.WorkingOnSite));
                available.TryGetValue(request.TypeId, out int left);
                int issued = Math.Min(need, left);
                if (issued > 0) available[request.TypeId] = checked(left - issued);
                allocations.Add(new Allocation(request, issued, checked(need - issued)));
            }

            if (status != CargoFit.Verdict.Compatible) return (status, null);
            var remaining = new List<Stock>();
            foreach (var item in available)
                remaining.Add(new Stock(item.Key, item.Value));
            return (status, new Plan(allocations, remaining));
        }
    }
}
