using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class GritSiloRoom
    {
        public enum Kind { Issue, Delivery }
        public enum Outcome { NotPlanned, InvalidInput, Shortage, OverCapacity, OutsideWindow, Planned }

        public readonly struct Movement
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly Kind Type;
            public readonly long Kg;

            public Movement(string id, long minute, Kind type, long kg)
            {
                Id = id;
                Minute = minute;
                Type = type;
                Kg = kg;
            }
        }

        public readonly struct Result
        {
            public readonly CargoFit.Verdict Fit;
            public readonly Outcome Status;
            // Last valid balance before the failed movement or before unloading at ETA.
            public readonly long StockKg;
            public readonly Movement? FailedMovement;
            public readonly long AcceptedKg;
            public readonly long RemainingKg;

            internal Result(CargoFit.Verdict fit, Outcome status, long stock = 0,
                Movement? failed = null, long accepted = 0, long remaining = 0)
            {
                Fit = fit;
                Status = status;
                StockKg = stock;
                FailedMovement = failed;
                AcceptedKg = accepted;
                RemainingKg = remaining;
            }
        }

        // Current stock includes movements through now. Service starts at ETA.
        public static Result Forecast(CargoFit.Feature? declared, long capacityKg, long stockKg,
            long truckKg, long now, long eta, IReadOnlyList<Movement> movements,
            (long From, long To, long ServiceMinutes)? window = null)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return new Result(fit, Outcome.NotPlanned);

            var invalid = new Result(fit, Outcome.InvalidInput);
            if (capacityKg <= 0 || stockKg < 0 || stockKg > capacityKg || truckKg < 0 ||
                now < 0 || eta < now || movements == null)
                return invalid;

            if (window.HasValue)
            {
                var w = window.Value;
                if (w.From < 0 || w.To <= w.From || w.ServiceMinutes < 0)
                    return invalid;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var pending = new List<Movement>();
            foreach (var m in movements)
            {
                if (string.IsNullOrWhiteSpace(m.Id) || m.Id.Trim() != m.Id || !ids.Add(m.Id) ||
                    m.Minute < 0 || m.Kg <= 0 || (m.Type != Kind.Issue && m.Type != Kind.Delivery))
                    return invalid;
                if (now < m.Minute && m.Minute <= eta)
                    pending.Add(m);
            }

            pending.Sort(Compare);
            foreach (var m in pending)
            {
                if (m.Type == Kind.Issue)
                {
                    if (m.Kg > stockKg)
                        return new Result(fit, Outcome.Shortage, stockKg, m);
                    stockKg -= m.Kg;
                }
                else
                {
                    if (m.Kg > capacityKg - stockKg)
                        return new Result(fit, Outcome.OverCapacity, stockKg, m);
                    stockKg += m.Kg;
                }
            }

            if (window.HasValue)
            {
                var w = window.Value;
                if (eta < w.From || eta >= w.To || w.ServiceMinutes > w.To - eta)
                    return new Result(fit, Outcome.OutsideWindow, stockKg);
            }

            long accepted = Math.Min(truckKg, capacityKg - stockKg);
            return new Result(fit, Outcome.Planned, stockKg, accepted: accepted, remaining: truckKg - accepted);
        }

        static int Compare(Movement a, Movement b)
        {
            int order = a.Minute.CompareTo(b.Minute);
            if (order != 0) return order;
            order = a.Type.CompareTo(b.Type);
            return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
        }
    }
}
