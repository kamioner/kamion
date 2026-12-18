using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicAisle
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string RecipientId;

            public Pallet(string id, string recipientId)
            {
                Id = id;
                RecipientId = recipientId;
            }
        }

        public readonly struct Lane
        {
            public readonly string Id;
            public readonly IReadOnlyList<Pallet> FromDoor;

            public Lane(string id, IReadOnlyList<Pallet> fromDoor)
            {
                Id = id;
                FromDoor = fromDoor;
            }
        }

        public enum Outcome { NotEvaluated, InvalidData, NoSolution, Success }

        public readonly struct Stop
        {
            public readonly string RecipientId;
            public readonly IReadOnlyList<string> TemporaryPalletIds;

            internal Stop(string recipientId, List<string> temporary)
            {
                RecipientId = recipientId;
                TemporaryPalletIds = temporary.AsReadOnly();
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            public readonly IReadOnlyList<Stop> Stops;
            public readonly long TotalTemporary;

            internal Result(CargoFit.Verdict fit, Outcome status, List<Stop> stops = null, long total = 0)
            {
                Fit = fit;
                Status = status;
                Stops = stops == null ? Array.Empty<Stop>() : (IReadOnlyList<Stop>)stops.AsReadOnly();
                TotalTemporary = total;
            }
        }

        // A visit unloads all matching pallets. Later visits to the same recipient are empty.
        public static Result Check(CargoFit.Feature? declared, IReadOnlyList<Lane> lanes,
            IReadOnlyList<string> visits)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            var invalid = new Result(fit, Outcome.InvalidData);
            if (lanes == null || visits == null) return invalid;

            var remaining = new SortedDictionary<string, List<Pallet>>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lane in lanes)
            {
                if (string.IsNullOrWhiteSpace(lane.Id) || lane.FromDoor == null ||
                    remaining.ContainsKey(lane.Id)) return invalid;

                var copy = new List<Pallet>();
                foreach (var pallet in lane.FromDoor)
                {
                    if (string.IsNullOrWhiteSpace(pallet.Id) ||
                        string.IsNullOrWhiteSpace(pallet.RecipientId) || !ids.Add(pallet.Id))
                        return invalid;
                    copy.Add(pallet);
                }
                remaining.Add(lane.Id, copy);
            }

            var stops = new List<Stop>();
            long total = 0;
            foreach (string recipient in visits)
            {
                if (string.IsNullOrWhiteSpace(recipient)) return invalid;
                var temporary = new List<string>();
                foreach (var lane in remaining.Values)
                {
                    int last = lane.FindLastIndex(p => p.RecipientId == recipient);
                    if (last < 0) continue;

                    // Stable removal leaves the blockers in their restored order.
                    for (int i = 0; i < last; i++)
                        if (lane[i].RecipientId != recipient)
                            temporary.Add(lane[i].Id);
                    lane.RemoveAll(p => p.RecipientId == recipient);
                }
                total = checked(total + temporary.Count);
                stops.Add(new Stop(recipient, temporary));
            }

            foreach (var lane in remaining.Values)
                if (lane.Count != 0) return new Result(fit, Outcome.NoSolution);
            return new Result(fit, Outcome.Success, stops, total);
        }
    }
}
