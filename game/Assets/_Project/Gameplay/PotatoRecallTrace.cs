using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoRecallTrace
    {
        public readonly struct Bin
        {
            public readonly string LotId;
            public readonly string BinId;
            public Bin(string lotId, string binId) => (LotId, BinId) = (lotId, binId);
        }

        public readonly struct Scan
        {
            public readonly string BinId;
            public readonly string RecipientId;
            public Scan(string binId, string recipientId) => (BinId, RecipientId) = (binId, recipientId);
        }

        public enum Outcome { NotEvaluated, InvalidData, UnknownLot, Found }

        public sealed class Result
        {
            public CargoFit.Verdict Fit { get; }
            public Outcome Status { get; }
            public IReadOnlyList<string> RecipientIds { get; }
            public IReadOnlyList<string> UnconfirmedBinIds { get; }

            internal Result(CargoFit.Verdict fit, Outcome status,
                List<string> recipients = null, List<string> unconfirmed = null)
            {
                Fit = fit;
                Status = status;
                RecipientIds = recipients == null ? Array.Empty<string>() : recipients.AsReadOnly();
                UnconfirmedBinIds = unconfirmed == null ? Array.Empty<string>() : unconfirmed.AsReadOnly();
            }
        }

        // One manifest per trip. Each bin is defined once, scans are repeatable events.
        public static Result Trace(CargoFit.Feature? declared, string lotId,
            IReadOnlyList<Bin> bins, IReadOnlyList<Scan> scans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotEvaluated);

            if (string.IsNullOrWhiteSpace(lotId) || bins == null || scans == null)
                return new Result(fit, Outcome.InvalidData);

            var allBins = new HashSet<string>(StringComparer.Ordinal);
            var pending = new HashSet<string>(StringComparer.Ordinal);
            foreach (var bin in bins)
            {
                if (string.IsNullOrWhiteSpace(bin.LotId) || string.IsNullOrWhiteSpace(bin.BinId)
                    || !allBins.Add(bin.BinId))
                    return new Result(fit, Outcome.InvalidData);
                if (bin.LotId == lotId)
                    pending.Add(bin.BinId);
            }

            var recipients = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var scan in scans)
            {
                if (string.IsNullOrWhiteSpace(scan.RecipientId) || !allBins.Contains(scan.BinId))
                    return new Result(fit, Outcome.InvalidData);
                if (pending.Contains(scan.BinId))
                    recipients.Add(scan.RecipientId);
            }

            if (pending.Count == 0)
                return new Result(fit, Outcome.UnknownLot);

            foreach (var scan in scans)
                pending.Remove(scan.BinId);

            var unconfirmed = new List<string>(pending);
            unconfirmed.Sort(StringComparer.Ordinal);
            return new Result(fit, Outcome.Found, new List<string>(recipients), unconfirmed);
        }
    }
}
