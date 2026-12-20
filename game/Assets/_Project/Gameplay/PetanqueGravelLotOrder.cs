using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueGravelLotOrder
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly string Fraction;
            public readonly int MoisturePercent;
            public readonly int Bags;

            public Lot(string id, string fraction, int moisturePercent, int bags)
            {
                Id = id;
                Fraction = fraction;
                MoisturePercent = moisturePercent;
                Bags = bags;
            }
        }

        public readonly struct Request
        {
            public readonly string CourtId;
            public readonly string Fraction;
            public readonly int MoisturePercent;
            public readonly int Bags;

            public Request(string courtId, string fraction, int moisturePercent, int bags)
            {
                CourtId = courtId;
                Fraction = fraction;
                MoisturePercent = moisturePercent;
                Bags = bags;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string CourtId, string LotId)> Assignments { get; }
            public IReadOnlyList<string> Unfulfilled { get; }

            internal Result(List<(string, string)> assignments, List<string> unfulfilled)
            {
                Assignments = assignments.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        // One request per court. Fraction codes and moisture must match exactly.
        public static (CargoFit.Verdict Status, Result Order) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Lot> lots, IReadOnlyList<Request> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var remaining = new int[lots.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < lots.Count; i++)
            {
                Lot lot = lots[i];
                Validate(ids, lot.Id, lot.Fraction, lot.MoisturePercent, lot.Bags, nameof(lots));
                remaining[i] = lot.Bags;
            }

            ids.Clear();
            var assignments = new List<(string, string)>();
            var unfulfilled = new List<string>();
            foreach (Request request in requests)
            {
                Validate(ids, request.CourtId, request.Fraction, request.MoisturePercent,
                    request.Bags, nameof(requests));
                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    if (remaining[i] < request.Bags || lots[i].Fraction != request.Fraction ||
                        lots[i].MoisturePercent != request.MoisturePercent) continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] && string.CompareOrdinal(lots[i].Id, lots[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfulfilled.Add(request.CourtId);
                    continue;
                }

                remaining[best] = checked(remaining[best] - request.Bags);
                assignments.Add((request.CourtId, lots[best].Id));
            }
            return (status, new Result(assignments, unfulfilled));
        }

        private static void Validate(HashSet<string> ids, string id, string fraction,
            int moisturePercent, int bags, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                throw new ArgumentException("Expected a unique nonblank ID.", parameter);
            if (string.IsNullOrWhiteSpace(fraction))
                throw new ArgumentException("Missing fraction code.", parameter);
            if (moisturePercent < 0 || moisturePercent > 100)
                throw new ArgumentOutOfRangeException(parameter, "Moisture must be between 0 and 100 percent.");
            if (bags <= 0)
                throw new ArgumentOutOfRangeException(parameter, "Bag count must be positive.");
        }
    }
}
