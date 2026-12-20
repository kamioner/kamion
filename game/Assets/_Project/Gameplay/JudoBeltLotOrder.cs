using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class JudoBeltLotOrder
    {
        public readonly struct Lot
        {
            public readonly string Id, Color;
            public readonly int LengthMm, Count;

            public Lot(string id, string color, int lengthMm, int count)
            {
                Id = id;
                Color = color;
                LengthMm = lengthMm;
                Count = count;
            }
        }

        public readonly struct Request
        {
            public readonly string Id, ClubId, Color;
            public readonly int LengthMm, Count;

            public Request(string id, string clubId, string color, int lengthMm, int count)
            {
                Id = id;
                ClubId = clubId;
                Color = color;
                LengthMm = lengthMm;
                Count = count;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<(string RequestId, string LotId)> Issued { get; }
            public IReadOnlyList<string> Unfulfilled { get; }

            internal Result(List<(string, string)> issued, List<string> unfulfilled)
            {
                Issued = issued.AsReadOnly();
                Unfulfilled = unfulfilled.AsReadOnly();
            }
        }

        // Invalid input raises ArgumentException. A shortage is a normal result.
        public static (CargoFit.Verdict Status, Result Allocation) Allocate(
            CargoFit.Feature? declared, IReadOnlyList<Lot> lots, IReadOnlyList<Request> requests)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (lots == null) throw new ArgumentNullException(nameof(lots));
            if (requests == null) throw new ArgumentNullException(nameof(requests));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var remaining = new int[lots.Count];
            for (int i = 0; i < lots.Count; i++)
            {
                var lot = lots[i];
                if (!ValidKey(lot.Id) || !ids.Add(lot.Id) || !ValidKey(lot.Color) ||
                    lot.LengthMm <= 0 || lot.Count < 0)
                    throw new ArgumentException($"Invalid lot at index {i}", nameof(lots));
                remaining[i] = lot.Count;
            }

            ids.Clear();
            var issued = new List<(string, string)>();
            var unfulfilled = new List<string>();
            foreach (var request in requests)
            {
                if (!ValidKey(request.Id) || !ids.Add(request.Id) || !ValidKey(request.ClubId) ||
                    !ValidKey(request.Color) || request.LengthMm <= 0 || request.Count <= 0)
                    throw new ArgumentException("Invalid or duplicate request", nameof(requests));

                int best = -1;
                for (int i = 0; i < lots.Count; i++)
                {
                    var lot = lots[i];
                    if (lot.Color != request.Color || lot.LengthMm != request.LengthMm ||
                        remaining[i] < request.Count) continue;

                    if (best < 0 || remaining[i] < remaining[best] ||
                        (remaining[i] == remaining[best] && string.CompareOrdinal(lot.Id, lots[best].Id) < 0))
                        best = i;
                }

                if (best < 0)
                {
                    unfulfilled.Add(request.Id);
                    continue;
                }

                // Only subtract a positive quantity already covered by this single lot.
                remaining[best] = checked(remaining[best] - request.Count);
                issued.Add((request.Id, lots[best].Id));
            }
            return (status, new Result(issued, unfulfilled));
        }

        private static bool ValidKey(string value) =>
            !string.IsNullOrWhiteSpace(value) && value == value.Trim();
    }
}
