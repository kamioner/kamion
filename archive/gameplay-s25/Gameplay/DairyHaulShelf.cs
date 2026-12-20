using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // WORKING_VALUE: shelf-life thresholds come from fictional scenario data.
    public static class DairyHaulShelf
    {
        public enum Outcome
        {
            Unknown,
            Incompatible,
            InvalidInput,
            AllAccepted,
            Partial,
            AllRejected
        }

        public enum LotStatus
        {
            Accepted,
            Expired,
            TooShort
        }

        public readonly struct Lot
        {
            public readonly string Id;
            public readonly long ExpiryMinute;

            public Lot(string id, long expiryMinute)
            {
                Id = id;
                ExpiryMinute = expiryMinute;
            }
        }

        public readonly struct Evaluation
        {
            public readonly string Id;
            public readonly long ExpiryMinute;
            public readonly long RemainingMinutes;
            public readonly LotStatus Status;

            internal Evaluation(string id, long expiryMinute, long remainingMinutes, LotStatus status)
            {
                Id = id;
                ExpiryMinute = expiryMinute;
                RemainingMinutes = remainingMinutes;
                Status = status;
            }
        }

        public sealed class Report
        {
            public long UnloadEndMinute { get; }
            public long MinimumRemainingMinutes { get; }
            public IReadOnlyList<Evaluation> Accepted { get; }
            public IReadOnlyList<Evaluation> Expired { get; }
            public IReadOnlyList<Evaluation> TooShort { get; }

            internal Report(
                long unloadEndMinute,
                long minimumRemainingMinutes,
                List<Evaluation> accepted,
                List<Evaluation> expired,
                List<Evaluation> tooShort)
            {
                UnloadEndMinute = unloadEndMinute;
                MinimumRemainingMinutes = minimumRemainingMinutes;
                Accepted = accepted.AsReadOnly();
                Expired = expired.AsReadOnly();
                TooShort = tooShort.AsReadOnly();
            }
        }

        // Equipment verdict takes precedence over input validation.
        // Simulation minutes are continuous; expiry is the exclusive end of validity [start, expiry).
        // A lot is Accepted only when RemainingMinutes > 0 and RemainingMinutes >= minimumRemainingMinutes.
        // Within each bucket, lots are ordered by ordinal ID for input-order independence.
        public static (Outcome Status, Report Result) Evaluate(
            CargoFit.Feature? declared,
            long unloadEndMinute,
            long minimumRemainingMinutes,
            IReadOnlyList<Lot> lots)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Outcome.Unknown, null);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (Outcome.Incompatible, null);

            if (unloadEndMinute < 0 || minimumRemainingMinutes < 0 || lots == null || lots.Count == 0)
                return (Outcome.InvalidInput, null);

            var sorted = new SortedDictionary<string, Lot>(StringComparer.Ordinal);
            foreach (var lot in lots)
            {
                if (string.IsNullOrWhiteSpace(lot.Id) ||
                    lot.Id != lot.Id.Trim() ||
                    lot.ExpiryMinute < 0 ||
                    sorted.ContainsKey(lot.Id))
                    return (Outcome.InvalidInput, null);

                sorted.Add(lot.Id, lot);
            }

            var accepted = new List<Evaluation>();
            var expired = new List<Evaluation>();
            var tooShort = new List<Evaluation>();

            foreach (var lot in sorted.Values)
            {
                // Both operands are non-negative, so subtraction cannot overflow long.
                long remaining = lot.ExpiryMinute - unloadEndMinute;
                if (remaining <= 0)
                {
                    expired.Add(new Evaluation(lot.Id, lot.ExpiryMinute, remaining, LotStatus.Expired));
                }
                else if (remaining < minimumRemainingMinutes)
                {
                    tooShort.Add(new Evaluation(lot.Id, lot.ExpiryMinute, remaining, LotStatus.TooShort));
                }
                else
                {
                    accepted.Add(new Evaluation(lot.Id, lot.ExpiryMinute, remaining, LotStatus.Accepted));
                }
            }

            Outcome status;
            if (expired.Count == 0 && tooShort.Count == 0)
                status = Outcome.AllAccepted;
            else if (accepted.Count == 0)
                status = Outcome.AllRejected;
            else
                status = Outcome.Partial;

            return (status, new Report(unloadEndMinute, minimumRemainingMinutes, accepted, expired, tooShort));
        }
    }
}
