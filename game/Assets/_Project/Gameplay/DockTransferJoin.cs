using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DockTransferJoin
    {
        public enum State { Unknown, Incompatible, Invalid, Waiting, Complete }

        public readonly struct Receipt
        {
            public readonly string BatchId;
            public readonly long Minute;

            public Receipt(string batchId, long minute)
            {
                BatchId = batchId;
                Minute = minute;
            }
        }

        public readonly struct Result
        {
            public readonly State Status;
            public readonly long? CompletedAt;
            public readonly IReadOnlyList<string> Missing;
            public readonly IReadOnlyList<string> Closing;

            internal Result(State status, long? completedAt = null,
                List<string> missing = null, List<string> closing = null)
            {
                Status = status;
                CompletedAt = completedAt;
                Missing = missing?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
                Closing = closing?.AsReadOnly() ?? (IReadOnlyList<string>)Array.Empty<string>();
            }
        }

        // Receipts are point events in simulation minutes since the shared epoch.
        public static Result Evaluate(CargoFit.Feature? declared, IEnumerable<string> requiredIds,
            IEnumerable<Receipt> receipts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit == CargoFit.Verdict.Unknown) return new Result(State.Unknown);
            if (fit != CargoFit.Verdict.Compatible) return new Result(State.Incompatible);
            if (requiredIds == null || receipts == null) return new Result(State.Invalid);

            var first = new Dictionary<string, long?>(StringComparer.Ordinal);
            foreach (string id in requiredIds)
            {
                if (string.IsNullOrWhiteSpace(id)) return new Result(State.Invalid);
                first[id] = null;
            }
            if (first.Count == 0) return new Result(State.Invalid);

            foreach (var receipt in receipts)
            {
                if (string.IsNullOrWhiteSpace(receipt.BatchId) || receipt.Minute < 0)
                    return new Result(State.Invalid);
                if (first.TryGetValue(receipt.BatchId, out long? previous) &&
                    (!previous.HasValue || receipt.Minute < previous.Value))
                    first[receipt.BatchId] = receipt.Minute;
            }

            var missing = new List<string>();
            long latest = 0;
            foreach (var entry in first)
            {
                if (!entry.Value.HasValue) missing.Add(entry.Key);
                else latest = Math.Max(latest, entry.Value.Value);
            }
            if (missing.Count > 0)
            {
                missing.Sort(StringComparer.Ordinal);
                return new Result(State.Waiting, missing: missing);
            }

            var closing = new List<string>();
            foreach (var entry in first)
                if (entry.Value == latest) closing.Add(entry.Key);
            closing.Sort(StringComparer.Ordinal);
            return new Result(State.Complete, latest, closing: closing);
        }
    }
}
