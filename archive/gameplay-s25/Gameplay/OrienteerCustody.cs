using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class OrienteerCustody
    {
        public enum Outcome { Complete, InvalidData, SenderMismatch }

        public readonly struct Transfer
        {
            public readonly long Minute;
            public readonly string ReaderId, SenderId, RecipientId;

            public Transfer(long minute, string readerId, string senderId, string recipientId)
            {
                Minute = minute;
                ReaderId = readerId;
                SenderId = senderId;
                RecipientId = recipientId;
            }
        }

        // FailedIndex is zero-based in the transfer log. Invalid data has no snapshot.
        public sealed class Result
        {
            public Outcome Status { get; }
            public int? FailedIndex { get; }
            public IReadOnlyDictionary<string, string> Holders { get; }

            internal Result(Outcome status, int? failedIndex = null,
                SortedDictionary<string, string> holders = null)
            {
                Status = status;
                FailedIndex = failedIndex;
                Holders = holders == null ? null : new ReadOnlyDictionary<string, string>(holders);
            }
        }

        static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        public static (CargoFit.Verdict Fit, Result Operation) Replay(
            CargoFit.Feature? declared,
            IReadOnlyList<(string ReaderId, string HolderId)> initial,
            IReadOnlyList<Transfer> transfers)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null);
            if (initial == null || initial.Count == 0 || transfers == null)
                return (fit, new Result(Outcome.InvalidData));

            var holders = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in initial)
            {
                if (!ValidId(entry.ReaderId) || !ValidId(entry.HolderId) ||
                    holders.ContainsKey(entry.ReaderId))
                    return (fit, new Result(Outcome.InvalidData));
                holders.Add(entry.ReaderId, entry.HolderId);
            }

            // Equal minutes retain log order. Never inspect events beyond the first failure.
            long previous = 0;
            for (int i = 0; i < transfers.Count; i++)
            {
                var move = transfers[i];
                if (move.Minute < previous || !ValidId(move.ReaderId) ||
                    !ValidId(move.SenderId) || !ValidId(move.RecipientId) ||
                    move.SenderId == move.RecipientId ||
                    !holders.TryGetValue(move.ReaderId, out var current))
                    return (fit, new Result(Outcome.InvalidData, i));

                if (current != move.SenderId)
                    return (fit, new Result(Outcome.SenderMismatch, i, holders));

                holders[move.ReaderId] = move.RecipientId;
                previous = move.Minute;
            }
            return (fit, new Result(Outcome.Complete, holders: holders));
        }
    }
}
