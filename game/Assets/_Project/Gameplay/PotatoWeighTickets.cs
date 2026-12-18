using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PotatoWeighTickets
    {
        public enum Direction { Entry, Exit }
        public enum Status
        {
            Unknown, Incompatible, InvalidData, MissingPair, DoubleEntry, DoubleExit,
            ExitBeforeEntry, MassIncrease, Matched
        }

        public readonly struct Ticket
        {
            public readonly string Id, TripId, VehicleId;
            public readonly Direction Kind;
            public readonly long Minute, MassKg;

            public Ticket(string id, string tripId, string vehicleId, Direction kind, long minute, long massKg)
            {
                Id = id;
                TripId = tripId;
                VehicleId = vehicleId;
                Kind = kind;
                Minute = minute;
                MassKg = massKg;
            }
        }

        public readonly struct Result
        {
            public readonly Status State;
            public readonly long? UnloadedKg;

            internal Result(Status state, long? unloadedKg = null)
            {
                State = state;
                UnloadedKg = unloadedKg;
            }
        }

        // Ticket IDs are unique across the supplied register. Repeated weighings have distinct IDs.
        public static Result Check(string tripId, string vehicleId, CargoFit.Feature? declared,
            IReadOnlyList<Ticket> tickets)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown) return new Result(Status.Unknown);
            if (fit.Status != CargoFit.Verdict.Compatible) return new Result(Status.Incompatible);

            if (string.IsNullOrWhiteSpace(tripId) || string.IsNullOrWhiteSpace(vehicleId) || tickets == null)
                return new Result(Status.InvalidData);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            Ticket? entry = null, exit = null;
            bool doubleEntry = false, doubleExit = false;
            foreach (var ticket in tickets)
            {
                if (string.IsNullOrWhiteSpace(ticket.Id) || !ids.Add(ticket.Id) ||
                    string.IsNullOrWhiteSpace(ticket.TripId) || string.IsNullOrWhiteSpace(ticket.VehicleId) ||
                    ticket.Minute < 0 || ticket.MassKg < 0 ||
                    (ticket.Kind != Direction.Entry && ticket.Kind != Direction.Exit))
                    return new Result(Status.InvalidData);

                if (ticket.TripId != tripId || ticket.VehicleId != vehicleId) continue;
                if (ticket.Kind == Direction.Entry)
                {
                    doubleEntry |= entry.HasValue;
                    entry = ticket;
                }
                else
                {
                    doubleExit |= exit.HasValue;
                    exit = ticket;
                }
            }

            if (doubleEntry) return new Result(Status.DoubleEntry);
            if (doubleExit) return new Result(Status.DoubleExit);
            if (!entry.HasValue || !exit.HasValue) return new Result(Status.MissingPair);

            var start = entry.Value;
            var end = exit.Value;
            if (end.Minute < start.Minute ||
                (end.Minute == start.Minute && string.CompareOrdinal(end.Id, start.Id) < 0))
                return new Result(Status.ExitBeforeEntry);
            if (end.MassKg > start.MassKg) return new Result(Status.MassIncrease);

            return new Result(Status.Matched, checked(start.MassKg - end.MassKg));
        }
    }
}
