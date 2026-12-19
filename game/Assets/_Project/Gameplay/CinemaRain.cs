using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CinemaRain
    {
        public readonly struct Hall
        {
            public readonly string Id;
            public readonly int Seats;
            public readonly string ScreenFormat;
            public readonly long TravelMinutes;
            public readonly long SetupMinutes;

            public Hall(string id, int seats, string screenFormat, long travelMinutes, long setupMinutes)
            {
                Id = id;
                Seats = seats;
                ScreenFormat = screenFormat;
                TravelMinutes = travelMinutes;
                SetupMinutes = setupMinutes;
            }
        }

        public readonly struct Plan
        {
            public readonly Hall Destination;
            public readonly long ArrivalMinute;
            public readonly long ReadyMinute;

            internal Plan(Hall destination, long arrivalMinute, long readyMinute)
            {
                Destination = destination;
                ArrivalMinute = arrivalMinute;
                ReadyMinute = readyMinute;
            }
        }

        public enum Outcome { CargoBlocked, InvalidData, NoHall, Selected }

        // Departure is the closure minute. A show already started is infeasible.
        public static (CargoFit.Verdict Fit, Outcome Status, Plan? Selection) Select(
            CargoFit.Feature? declared, long closureMinute, long showMinute,
            int requiredSeats, string screenFormat, IReadOnlyList<Hall> halls)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.CargoBlocked, null);

            if (closureMinute < 0 || showMinute < 0 || requiredSeats <= 0 ||
                !ValidKey(screenFormat) || halls == null)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Plan? best = null;
            foreach (var hall in halls)
            {
                if (!ValidKey(hall.Id) || !ids.Add(hall.Id) || !ValidKey(hall.ScreenFormat) ||
                    hall.Seats <= 0 || hall.TravelMinutes < 0 || hall.SetupMinutes < 0 ||
                    hall.TravelMinutes > long.MaxValue - closureMinute)
                    return (fit, Outcome.InvalidData, null);

                long arrival = closureMinute + hall.TravelMinutes;
                if (hall.SetupMinutes > long.MaxValue - arrival)
                    return (fit, Outcome.InvalidData, null);

                long ready = arrival + hall.SetupMinutes;
                if (ready > showMinute || hall.Seats < requiredSeats ||
                    !string.Equals(hall.ScreenFormat, screenFormat, StringComparison.Ordinal))
                    continue;

                if (!best.HasValue || arrival < best.Value.ArrivalMinute ||
                    (arrival == best.Value.ArrivalMinute &&
                     string.CompareOrdinal(hall.Id, best.Value.Destination.Id) < 0))
                    best = new Plan(hall, arrival, ready);
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.NoHall, best);
        }

        private static bool ValidKey(string value) =>
            !string.IsNullOrWhiteSpace(value) && value.Trim() == value;
    }
}
