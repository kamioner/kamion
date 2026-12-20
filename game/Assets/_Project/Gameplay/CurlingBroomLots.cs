using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CurlingBroomLots
    {
        public readonly struct Lot
        {
            public readonly string Id;
            public readonly int LengthMm;
            public readonly int Count;

            public Lot(string id, int lengthMm, int count)
            {
                Id = id;
                LengthMm = lengthMm;
                Count = count;
            }
        }

        public readonly struct Request
        {
            public readonly string TeamId;
            public readonly int LengthMm;
            public readonly int Count;

            public Request(string teamId, int lengthMm, int count)
            {
                TeamId = teamId;
                LengthMm = lengthMm;
                Count = count;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string TeamId, string LotId)> Issued { get; }
            public IReadOnlyList<Request> Unfilled { get; }

            internal Result(List<(string, string)> issued, List<Request> unfilled)
            {
                Issued = issued.AsReadOnly();
                Unfilled = unfilled.AsReadOnly();
            }
        }

        // One request per team. Invalid inputs throw; shortages remain in Unfilled.
        public static (CargoFit.Verdict Status, Result Allocation) Allocate(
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
                Validate(ids, lot.Id, lot.LengthMm, lot.Count, nameof(lots));
                remaining[i] = lot.Count;
            }

            ids.Clear();
            var issued = new List<(string, string)>();
            var unfilled = new List<Request>();
            foreach (Request request in requests)
            {
                Validate(ids, request.TeamId, request.LengthMm, request.Count, nameof(requests));
                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    if (lots[i].LengthMm != request.LengthMm || remaining[i] < request.Count)
                        continue;
                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] &&
                         string.CompareOrdinal(lots[i].Id, lots[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfilled.Add(request);
                    continue;
                }

                remaining[best] = checked(remaining[best] - request.Count);
                issued.Add((request.TeamId, lots[best].Id));
            }
            return (status, new Result(issued, unfilled));
        }

        private static void Validate(HashSet<string> ids, string id, int lengthMm, int count, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                throw new ArgumentException("Expected a nonblank, unique ID.", parameter);
            if (lengthMm <= 0 || count <= 0)
                throw new ArgumentException("Length and count must be positive.", parameter);
        }
    }
}
