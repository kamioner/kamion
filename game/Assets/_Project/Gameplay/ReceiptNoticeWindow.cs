using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ReceiptNoticeWindow
    {
        public readonly struct Attempt
        {
            public readonly string Id;
            public readonly long Seconds;
            public readonly bool Successful;

            public Attempt(string id, long seconds, bool successful)
            {
                Id = id;
                Seconds = seconds;
                Successful = successful;
            }
        }

        public enum State { Unknown, Incompatible, Open, Overdue, OnTime, Late }

        public readonly struct Result
        {
            public readonly State Status;
            public readonly long? DeadlineSeconds;
            public readonly Attempt? FirstSuccess;
            // For an open case only. Negative means overdue.
            public readonly long? RemainingSeconds;

            internal Result(State status, long? deadline = null, Attempt? first = null, long? remaining = null)
            {
                Status = status;
                DeadlineSeconds = deadline;
                FirstSuccess = first;
                RemainingSeconds = remaining;
            }
        }

        // Absolute simulation seconds for one delivery. Both receipt and deadline are valid instants.
        public static Result Evaluate(CargoFit.Feature? declared, long receiptSeconds, long limitSeconds,
            long nowSeconds, IReadOnlyList<Attempt> attempts)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(State.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(State.Incompatible);

            if (receiptSeconds < 0) throw new ArgumentOutOfRangeException(nameof(receiptSeconds));
            if (limitSeconds < 0) throw new ArgumentOutOfRangeException(nameof(limitSeconds));
            if (nowSeconds < receiptSeconds) throw new ArgumentOutOfRangeException(nameof(nowSeconds));
            if (attempts == null) throw new ArgumentNullException(nameof(attempts));

            long deadline = checked(receiptSeconds + limitSeconds);
            Attempt? first = null;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var attempt in attempts)
            {
                if (string.IsNullOrWhiteSpace(attempt.Id) || !ids.Add(attempt.Id))
                    throw new ArgumentException("Każda próba wymaga unikalnego ID.", nameof(attempts));
                if (attempt.Seconds < receiptSeconds)
                    throw new ArgumentException("Próba poprzedza odbiór.", nameof(attempts));
                if (!attempt.Successful || attempt.Seconds > nowSeconds) continue;

                if (!first.HasValue || attempt.Seconds < first.Value.Seconds ||
                    (attempt.Seconds == first.Value.Seconds &&
                     StringComparer.Ordinal.Compare(attempt.Id, first.Value.Id) < 0))
                    first = attempt;
            }

            if (first.HasValue)
                return new Result(first.Value.Seconds <= deadline ? State.OnTime : State.Late, deadline, first);

            return new Result(nowSeconds <= deadline ? State.Open : State.Overdue,
                deadline, remaining: deadline - nowSeconds);
        }
    }
}
