using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RailRelay
    {
        public enum Outcome { InvalidInput, Unknown, Incompatible, NoSolution, Selected }

        public readonly struct Tractor
        {
            public readonly string Id, Company, Coupling;
            public readonly long AvailableFrom, TravelMinutes;

            public Tractor(string id, string company, string coupling, long availableFrom, long travelMinutes)
            {
                Id = id;
                Company = company;
                Coupling = coupling;
                AvailableFrom = availableFrom;
                TravelMinutes = travelMinutes;
            }
        }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly string TractorId;
            public readonly long? Arrival, Pickup;

            internal Result(Outcome status, string tractorId = null, long? arrival = null, long? pickup = null)
            {
                Status = status;
                TractorId = tractorId;
                Arrival = arrival;
                Pickup = pickup;
            }
        }

        // Absolute simulation minutes. Early arrivals wait for the rail trailer.
        // Rank by physical arrival, then ordinal ID. Pickup must fall in [from, until).
        public static Result Select(CargoFit.Feature? declared, string company, string coupling,
            long now, long from, long until, IReadOnlyList<Tractor> fleet)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return new Result(fit.Status == CargoFit.Verdict.Incompatible
                    ? Outcome.Incompatible : Outcome.Unknown);

            if (string.IsNullOrWhiteSpace(company) || string.IsNullOrWhiteSpace(coupling) ||
                now < 0 || from < 0 || until <= from || fleet == null)
                return new Result(Outcome.InvalidInput);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var best = new Result(Outcome.NoSolution);
            foreach (var tractor in fleet)
            {
                if (string.IsNullOrWhiteSpace(tractor.Id) || !ids.Add(tractor.Id) ||
                    string.IsNullOrWhiteSpace(tractor.Company) || string.IsNullOrWhiteSpace(tractor.Coupling) ||
                    tractor.AvailableFrom < 0 || tractor.TravelMinutes < 0)
                    return new Result(Outcome.InvalidInput);

                if (tractor.Company != company || tractor.Coupling != coupling)
                    continue;

                long departure = Math.Max(now, tractor.AvailableFrom);
                if (tractor.TravelMinutes > long.MaxValue - departure)
                    return new Result(Outcome.InvalidInput);

                long arrival = departure + tractor.TravelMinutes;
                if (arrival >= until)
                    continue;

                if (!best.Arrival.HasValue || arrival < best.Arrival.Value ||
                    (arrival == best.Arrival.Value && string.CompareOrdinal(tractor.Id, best.TractorId) < 0))
                    best = new Result(Outcome.Selected, tractor.Id, arrival, Math.Max(from, arrival));
            }
            return best;
        }
    }
}
