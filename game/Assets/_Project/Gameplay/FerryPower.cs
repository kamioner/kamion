using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FerryPower
    {
        public const CargoFit.Feature Required =
            CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;

        public enum State { Unknown, Incompatible, Complete, InvalidRange, Overflow }

        // Half-open simulation minutes from one epoch. A gap carries the ID of
        // the connection ending the outage, or the voyage ID at arrival.
        public readonly struct Interval
        {
            public readonly string Id;
            public readonly long From, To;

            public Interval(string id, long from, long to)
            {
                Id = id;
                From = from;
                To = to;
            }
        }

        public readonly struct Result
        {
            public readonly State Status;
            public readonly IReadOnlyList<Interval> Gaps;
            public readonly long? LongestMinutes;
            public readonly Interval? Longest;

            internal Result(State status, List<Interval> gaps = null)
            {
                Status = status;
                Gaps = gaps?.AsReadOnly();
                Longest = null;
                LongestMinutes = null;
                if (gaps == null) return;

                LongestMinutes = 0;
                foreach (var gap in gaps)
                {
                    long duration = checked(gap.To - gap.From);
                    if (duration > LongestMinutes ||
                        (duration == LongestMinutes &&
                         string.CompareOrdinal(gap.Id, Longest.Value.Id) < 0))
                    {
                        Longest = gap;
                        LongestMinutes = duration;
                    }
                }
            }
        }

        public static Result Check(CargoFit.Feature? declared, Interval? voyage,
            IReadOnlyList<Interval> connections)
        {
            var fit = CargoFit.Check(Required, declared);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(State.Incompatible);
            if (fit.Status != CargoFit.Verdict.Compatible || !voyage.HasValue ||
                connections == null || string.IsNullOrWhiteSpace(voyage.Value.Id))
                return new Result(State.Unknown);

            var trip = voyage.Value;
            var covered = new List<Interval>();
            try
            {
                if (checked(trip.To - trip.From) <= 0) return new Result(State.InvalidRange);
                foreach (var period in connections)
                {
                    if (string.IsNullOrWhiteSpace(period.Id)) return new Result(State.Unknown);
                    if (checked(period.To - period.From) <= 0) return new Result(State.InvalidRange);
                    long from = Math.Max(trip.From, period.From);
                    long to = Math.Min(trip.To, period.To);
                    if (from < to) covered.Add(new Interval(period.Id, from, to));
                }
            }
            catch (OverflowException)
            {
                return new Result(State.Overflow);
            }

            covered.Sort((a, b) => a.From != b.From
                ? a.From.CompareTo(b.From) : string.CompareOrdinal(a.Id, b.Id));
            var gaps = new List<Interval>();
            long cursor = trip.From;
            foreach (var period in covered)
            {
                if (cursor < period.From) gaps.Add(new Interval(period.Id, cursor, period.From));
                cursor = Math.Max(cursor, period.To);
            }
            if (cursor < trip.To) gaps.Add(new Interval(trip.Id, cursor, trip.To));
            return new Result(State.Complete, gaps);
        }
    }
}
