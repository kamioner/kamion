using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class NewsprintReserve
    {
        public readonly struct Request
        {
            public readonly string Id, PointId;
            public readonly long Copies, EtaMinute, DeadlineMinute;

            public Request(string id, string pointId, long copies, long etaMinute, long deadlineMinute)
            {
                Id = id;
                PointId = pointId;
                Copies = copies;
                EtaMinute = etaMinute;
                DeadlineMinute = deadlineMinute;
            }
        }

        public enum Reason { Late, InsufficientStock }

        public sealed class Result
        {
            public CargoFit.Verdict Status { get; }
            public long Remaining { get; }
            public IReadOnlyList<Request> Allocations { get; }
            public IReadOnlyList<(Request Request, Reason Reason)> Skipped { get; }

            internal Result(CargoFit.Verdict status, long remaining, List<Request> allocations,
                List<(Request, Reason)> skipped)
            {
                Status = status;
                Remaining = remaining;
                Allocations = allocations.AsReadOnly();
                Skipped = skipped.AsReadOnly();
            }
        }

        public static Result Plan(CargoFit.Feature? declared, long stock, IEnumerable<Request> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var allocations = new List<Request>();
            var skipped = new List<(Request, Reason)>();
            if (status != CargoFit.Verdict.Compatible)
                return new Result(status, stock, allocations, skipped);

            if (stock < 0) throw new ArgumentOutOfRangeException(nameof(stock));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<Request>();
            foreach (var request in requests)
            {
                if (string.IsNullOrWhiteSpace(request.Id) || string.IsNullOrWhiteSpace(request.PointId))
                    throw new ArgumentException("Missing request or point ID.", nameof(requests));
                if (!ids.Add(request.Id))
                    throw new ArgumentException("Duplicate request ID.", nameof(requests));
                if (request.Copies <= 0 || request.EtaMinute < 0 || request.DeadlineMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(requests));
                ordered.Add(request);
            }

            ordered.Sort((a, b) =>
            {
                int byDeadline = a.DeadlineMinute.CompareTo(b.DeadlineMinute);
                return byDeadline != 0 ? byDeadline : string.CompareOrdinal(a.Id, b.Id);
            });

            foreach (var request in ordered)
            {
                if (request.EtaMinute > request.DeadlineMinute)
                    skipped.Add((request, Reason.Late));
                else if (request.Copies > stock)
                    skipped.Add((request, Reason.InsufficientStock));
                else
                {
                    stock = checked(stock - request.Copies);
                    allocations.Add(request);
                }
            }
            return new Result(status, stock, allocations, skipped);
        }
    }
}
