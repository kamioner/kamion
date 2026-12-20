using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchestraShuttle
    {
        public enum Status { Blocked, InvalidData, Infeasible, Planned }

        public readonly struct Pickup
        {
            public readonly string Id;
            public readonly int Pallets, OpenMinute, CloseMinute, ServiceMinutes;

            public Pickup(string id, int pallets, int openMinute, int closeMinute, int serviceMinutes)
            {
                Id = id;
                Pallets = pallets;
                OpenMinute = openMinute;
                CloseMinute = closeMinute;
                ServiceMinutes = serviceMinutes;
            }

            internal bool Valid => !string.IsNullOrWhiteSpace(Id) && Pallets > 0 &&
                OpenMinute >= 0 && CloseMinute >= OpenMinute && ServiceMinutes >= 0;
        }

        public readonly struct Leg
        {
            public readonly string From, To;
            public readonly int Minutes, Meters;

            public Leg(string from, string to, int minutes, int meters)
            {
                From = from;
                To = to;
                Minutes = minutes;
                Meters = meters;
            }
        }

        public readonly struct Visit
        {
            public readonly string Id;
            public readonly long Arrival, ServiceStart, Departure;
            public readonly int PalletsAfter;

            internal Visit(string id, long arrival, long serviceStart, long departure, int palletsAfter)
            {
                Id = id;
                Arrival = arrival;
                ServiceStart = serviceStart;
                Departure = departure;
                PalletsAfter = palletsAfter;
            }
        }

        public sealed class Plan
        {
            public long Meters { get; }
            // One visit per leg, including the final unload.
            public IReadOnlyList<Visit> Visits { get; }
            public bool Split => Visits.Count == 4;

            internal Plan(long meters, List<Visit> visits)
            {
                Meters = meters;
                Visits = visits.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Fit, Status State, Plan Route) Choose(
            CargoFit.Feature? declared, string depot, Pickup a, Pickup b,
            IReadOnlyList<Leg> legs, int startMinute, int capacity, int unloadMinutes)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Status.Blocked, null);

            if (string.IsNullOrWhiteSpace(depot) || !a.Valid || !b.Valid ||
                a.Id == b.Id || a.Id == depot || b.Id == depot ||
                startMinute < 0 || capacity <= 0 || unloadMinutes < 0 ||
                legs == null || legs.Count != 6)
                return (fit, Status.InvalidData, null);

            // Six distinct directed edges between three known nodes imply completeness.
            var map = new Dictionary<(string, string), Leg>();
            bool Known(string id) => id == depot || id == a.Id || id == b.Id;
            foreach (var leg in legs)
            {
                if (!Known(leg.From) || !Known(leg.To) || leg.From == leg.To ||
                    leg.Minutes < 0 || leg.Meters < 0 || !map.TryAdd((leg.From, leg.To), leg))
                    return (fit, Status.InvalidData, null);
            }

            // First minimum wins: ordinal pickup order, then fewer trips.
            if (string.CompareOrdinal(a.Id, b.Id) > 0) (a, b) = (b, a);
            Plan best = null;
            TryOrder(a, b, false);
            TryOrder(a, b, true);
            TryOrder(b, a, false);
            TryOrder(b, a, true);
            return (fit, best == null ? Status.Infeasible : Status.Planned, best);

            void TryOrder(Pickup first, Pickup second, bool split)
            {
                // At most four legs and four services with Int32 inputs fit in Int64.
                long time = startMinute, meters = 0, load = 0;
                string current = depot;
                var visits = new List<Visit>(4);
                if (!Collect(first)) return;
                if (split) Unload();
                if (!Collect(second)) return;
                Unload();
                if (best == null || meters < best.Meters) best = new Plan(meters, visits);

                void Drive(string to)
                {
                    var leg = map[(current, to)];
                    time += leg.Minutes;
                    meters += leg.Meters;
                    current = to;
                }

                bool Collect(Pickup stop)
                {
                    load += stop.Pallets;
                    if (load > capacity) return false;
                    Drive(stop.Id);
                    long begin = Math.Max(time, stop.OpenMinute);
                    long end = begin + stop.ServiceMinutes;
                    if (end > stop.CloseMinute) return false;
                    visits.Add(new Visit(current, time, begin, end, (int)load));
                    time = end;
                    return true;
                }

                void Unload()
                {
                    Drive(depot);
                    load = 0;
                    visits.Add(new Visit(depot, time, time, time + unloadMinutes, 0));
                    time += unloadMinutes;
                }
            }
        }
    }
}
