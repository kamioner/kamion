using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class FlaxOilQueue
    {
        public readonly struct Press
        {
            public readonly string Id;
            public readonly long FreeAtMinute;

            public Press(string id, long freeAtMinute)
            {
                Id = id;
                FreeAtMinute = freeAtMinute;
            }
        }

        public readonly struct Delivery
        {
            public readonly string Id;
            public readonly long ArrivalMinute, DurationMinutes;

            public Delivery(string id, long arrivalMinute, long durationMinutes)
            {
                Id = id;
                ArrivalMinute = arrivalMinute;
                DurationMinutes = durationMinutes;
            }
        }

        public readonly struct Assignment
        {
            public readonly string DeliveryId, PressId;
            public readonly long StartMinute, EndMinute, WaitMinutes;

            internal Assignment(Delivery delivery, string pressId, long start)
            {
                DeliveryId = delivery.Id;
                PressId = pressId;
                StartMinute = start;
                EndMinute = checked(start + delivery.DurationMinutes);
                WaitMinutes = start - delivery.ArrivalMinute;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, Infeasible, Scheduled }

        // All deliveries belong to the same pallet declaration. Only Scheduled returns a plan.
        public static (CargoFit.Verdict Verdict, Outcome Status, IReadOnlyList<Assignment> Plan)
            Schedule(IReadOnlyList<Press> presses, IReadOnlyList<Delivery> deliveries,
                CargoFit.Feature? declared)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, Outcome.CargoBlocked, null);
            if (presses == null || deliveries == null)
                return (verdict, Outcome.InvalidData, null);

            var free = new List<Press>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var press in presses)
            {
                if (!ValidId(press.Id) || !ids.Add(press.Id) || press.FreeAtMinute < 0)
                    return (verdict, Outcome.InvalidData, null);
                free.Add(press);
            }

            ids.Clear();
            var queue = new List<Delivery>();
            foreach (var delivery in deliveries)
            {
                if (!ValidId(delivery.Id) || !ids.Add(delivery.Id) ||
                    delivery.ArrivalMinute < 0 || delivery.DurationMinutes <= 0)
                    return (verdict, Outcome.InvalidData, null);
                queue.Add(delivery);
            }
            if (free.Count == 0 && queue.Count > 0)
                return (verdict, Outcome.Infeasible, null);

            queue.Sort((a, b) => a.ArrivalMinute != b.ArrivalMinute
                ? a.ArrivalMinute.CompareTo(b.ArrivalMinute)
                : string.CompareOrdinal(a.Id, b.Id));
            free.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

            var plan = new List<Assignment>();
            foreach (var delivery in queue)
            {
                // In ID order the first idle press wins, even if another was idle longer.
                int best = 0;
                long start = Math.Max(delivery.ArrivalMinute, free[0].FreeAtMinute);
                for (int i = 1; i < free.Count && start > delivery.ArrivalMinute; i++)
                {
                    long candidate = Math.Max(delivery.ArrivalMinute, free[i].FreeAtMinute);
                    if (candidate >= start) continue;
                    start = candidate;
                    best = i;
                }

                if (start > long.MaxValue - delivery.DurationMinutes)
                    return (verdict, Outcome.InvalidData, null);
                var item = new Assignment(delivery, free[best].Id, start);
                plan.Add(item);
                free[best] = new Press(item.PressId, item.EndMinute);
            }
            return (verdict, Outcome.Scheduled, plan.AsReadOnly());
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
