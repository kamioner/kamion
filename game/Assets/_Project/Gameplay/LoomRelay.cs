using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Dowóz palet do pracowni. Wszystkie czasy w minutach symulacji, bez resetu o północy.</summary>
    public static class LoomRelay
    {
        public enum Outcome { InvalidData, Infeasible, OnTime }

        public readonly struct Leg
        {
            public readonly string Id;
            public readonly long DriveMinutes, OpensAt, ServiceMinutes, ClassStartsAt;

            public Leg(string id, long driveMinutes, long opensAt, long serviceMinutes, long classStartsAt)
            {
                Id = id;
                DriveMinutes = driveMinutes;
                OpensAt = opensAt;
                ServiceMinutes = serviceMinutes;
                ClassStartsAt = classStartsAt;
            }
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly long Arrival, WaitMinutes, Completion, LateMinutes;

            internal Stop(Leg leg, long departure)
            {
                Id = leg.Id;
                Arrival = checked(departure + leg.DriveMinutes);
                long start = Math.Max(Arrival, leg.OpensAt);
                WaitMinutes = start - Arrival;
                Completion = checked(start + leg.ServiceMinutes);
                LateMinutes = Math.Max(0L, Completion - leg.ClassStartsAt);
            }
        }

        public sealed class Report
        {
            public Outcome Status { get; }
            public IReadOnlyList<Stop> Stops { get; }

            internal Report(Outcome status, Stop[] stops)
            {
                Status = status;
                Stops = Array.AsReadOnly(stops);
            }
        }

        private static readonly Report Invalid = new Report(Outcome.InvalidData, Array.Empty<Stop>());

        // Obsługa [start, koniec) może skończyć się w chwili rozpoczęcia zajęć.
        // Niewykonalność terminowa nie przerywa trasy. Błąd danych unieważnia cały raport.
        public static (CargoFit.Verdict Verdict, Report Result) Plan(
            CargoFit.Feature? declared, long departure, IReadOnlyList<Leg> route)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);
            if (departure < 0 || route == null || route.Count == 0) return (verdict, Invalid);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var stops = new Stop[route.Count];
            var status = Outcome.OnTime;
            for (int i = 0; i < stops.Length; i++)
            {
                Leg leg = route[i];
                if (string.IsNullOrWhiteSpace(leg.Id) || leg.Id != leg.Id.Trim() || !ids.Add(leg.Id) ||
                    leg.DriveMinutes < 0 || leg.OpensAt < 0 || leg.ServiceMinutes < 0 || leg.ClassStartsAt < 0)
                    return (verdict, Invalid);

                try
                {
                    stops[i] = new Stop(leg, departure);
                }
                catch (OverflowException)
                {
                    return (verdict, Invalid);
                }

                departure = stops[i].Completion;
                if (stops[i].LateMinutes > 0) status = Outcome.Infeasible;
            }
            return (verdict, new Report(status, stops));
        }
    }
}
