using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CurlingSliderLoan
    {
        public enum Outcome
        {
            Blocked,
            InvalidData,
            Ready,
            DeliveryRequired
        }

        public readonly struct Stock
        {
            public readonly string SizeId;
            public readonly long OnSite;

            public Stock(string sizeId, long onSite)
            {
                SizeId = sizeId;
                OnSite = onSite;
            }
        }

        public readonly struct Reservation
        {
            public readonly string Id;
            public readonly string TeamId;
            public readonly string SizeId;
            public readonly long FromMinute;
            public readonly long UntilMinute;
            public readonly long Quantity;

            public Reservation(
                string id,
                string teamId,
                string sizeId,
                long fromMinute,
                long untilMinute,
                long quantity)
            {
                Id = id;
                TeamId = teamId;
                SizeId = sizeId;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
                Quantity = quantity;
            }
        }

        public readonly struct Demand
        {
            public readonly string SizeId;
            public readonly long OnSite;
            public readonly long Peak;
            public readonly long ToDeliver;

            internal Demand(Stock stock, long peak)
            {
                SizeId = stock.SizeId;
                OnSite = stock.OnSite;
                Peak = peak;
                ToDeliver = peak > stock.OnSite ? peak - stock.OnSite : 0L;
            }
        }

        private readonly struct LoanEvent
        {
            public readonly long Minute;
            public readonly long Delta;
            public readonly int Index;

            public LoanEvent(long minute, long delta, int index)
            {
                Minute = minute;
                Delta = delta;
                Index = index;
            }
        }

        private sealed class Schedule
        {
            public readonly Stock Stock;
            public readonly List<LoanEvent> Events = new List<LoanEvent>();

            public Schedule(Stock stock)
            {
                Stock = stock;
            }

            public bool TryPeak(out long peak)
            {
                Events.Sort((a, b) =>
                {
                    int time = a.Minute.CompareTo(b.Minute);
                    if (time != 0)
                        return time;

                    // Half-open [FromMinute, UntilMinute): returns precede issues at the same minute.
                    // Within the same minute and kind, preserve the input event order.
                    int kind = Math.Sign(a.Delta).CompareTo(Math.Sign(b.Delta));
                    return kind != 0 ? kind : a.Index.CompareTo(b.Index);
                });

                long active = 0;
                peak = 0;
                foreach (var e in Events)
                {
                    if (e.Delta > 0)
                    {
                        if (e.Delta > long.MaxValue - active)
                            return false;
                        active += e.Delta;
                    }
                    else
                    {
                        long returned = -e.Delta;
                        if (active < returned)
                            return false;
                        active -= returned;
                    }

                    if (active > peak)
                        peak = active;
                }

                return true;
            }
        }

        // DeliveryRequired distinguishes an infeasible on-site stock schedule from InvalidData.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Demand> Sizes) Calculate(
            CargoFit.Feature? declared,
            IReadOnlyList<Stock> stock,
            IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            var invalid = (fit, Outcome.InvalidData, (IReadOnlyList<Demand>)null);
            if (stock == null || reservations == null)
                return invalid;

            var schedules = new SortedDictionary<string, Schedule>(StringComparer.Ordinal);
            for (int i = 0; i < stock.Count; i++)
            {
                var item = stock[i];
                if (string.IsNullOrWhiteSpace(item.SizeId) ||
                    item.OnSite < 0 ||
                    schedules.ContainsKey(item.SizeId))
                    return invalid;

                schedules.Add(item.SizeId, new Schedule(item));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < reservations.Count; i++)
            {
                var r = reservations[i];
                if (string.IsNullOrWhiteSpace(r.Id) ||
                    !ids.Add(r.Id) ||
                    string.IsNullOrWhiteSpace(r.TeamId) ||
                    string.IsNullOrWhiteSpace(r.SizeId) ||
                    !schedules.TryGetValue(r.SizeId, out var schedule) ||
                    r.FromMinute < 0 ||
                    r.UntilMinute <= r.FromMinute ||
                    r.Quantity <= 0)
                    return invalid;

                schedule.Events.Add(new LoanEvent(r.FromMinute, r.Quantity, i));
                schedule.Events.Add(new LoanEvent(r.UntilMinute, -r.Quantity, i));
            }

            var result = new List<Demand>(schedules.Count);
            var status = Outcome.Ready;
            foreach (var schedule in schedules.Values)
            {
                if (!schedule.TryPeak(out long peak))
                    return invalid;

                var demand = new Demand(schedule.Stock, peak);
                if (demand.ToDeliver > 0)
                    status = Outcome.DeliveryRequired;

                result.Add(demand);
            }

            return (fit, status, result.AsReadOnly());
        }
    }
}
