using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BrassScoreLotOrder
    {
        public readonly struct Lot
        {
            public readonly string Id, Program, Key;
            public readonly int Sets;

            public Lot(string id, string program, string key, int sets)
            {
                Id = id;
                Program = program;
                Key = key;
                Sets = sets;
            }
        }

        public readonly struct Request
        {
            public readonly string OrchestraId, Program, Key;
            public readonly int Sets;

            public Request(string orchestraId, string program, string key, int sets)
            {
                OrchestraId = orchestraId;
                Program = program;
                Key = key;
                Sets = sets;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string OrchestraId, string LotId)> Issued { get; }
            public IReadOnlyList<string> Unfulfilled { get; }

            internal Result(List<(string, string)> issued, List<string> unfulfilled)
            {
                Issued = issued.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        // One request per orchestra. Missing repertoire is a shortage, not invalid input.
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
                var lot = lots[i];
                Validate(ids, lot.Id, lot.Program, lot.Key, nameof(lots));
                if (lot.Sets < 0) throw new ArgumentOutOfRangeException(nameof(lots));
                remaining[i] = lot.Sets;
            }

            ids.Clear();
            var issued = new List<(string, string)>();
            var unfulfilled = new List<string>();
            foreach (var request in requests)
            {
                Validate(ids, request.OrchestraId, request.Program, request.Key, nameof(requests));
                if (request.Sets <= 0) throw new ArgumentOutOfRangeException(nameof(requests));

                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    var lot = lots[i];
                    if (remaining[i] < request.Sets || lot.Program != request.Program ||
                        lot.Key != request.Key) continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] && string.CompareOrdinal(lot.Id, lots[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfulfilled.Add(request.OrchestraId);
                    continue;
                }

                remaining[best] = checked(remaining[best] - request.Sets);
                issued.Add((request.OrchestraId, lots[best].Id));
            }
            return (status, new Result(issued, unfulfilled));
        }

        private static void Validate(HashSet<string> ids, string id, string program, string key, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(program) ||
                string.IsNullOrWhiteSpace(key) || !ids.Add(id))
                throw new ArgumentException("Expected a unique ID, program and musical key.", parameter);
        }
    }
}
