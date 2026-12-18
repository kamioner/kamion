using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KayakShuttle
    {
        public readonly struct Detour
        {
            public readonly string Id;
            public readonly long OutboundMinutes, ServiceMinutes, ReturnMinutes;
            public readonly long RevenueGrosz, CostGrosz;

            public Detour(string id, long outboundMinutes, long serviceMinutes, long returnMinutes,
                long revenueGrosz, long costGrosz)
            {
                Id = id;
                OutboundMinutes = outboundMinutes;
                ServiceMinutes = serviceMinutes;
                ReturnMinutes = returnMinutes;
                RevenueGrosz = revenueGrosz;
                CostGrosz = costGrosz;
            }
        }

        public readonly struct Option
        {
            public readonly string Id;
            public readonly long ReturnMinute, SlackMinutes, ProfitGrosz;
            public bool Feasible => SlackMinutes >= 0;

            internal Option(Detour trip, long departure, long pickup)
            {
                Id = trip.Id;
                ReturnMinute = checked(departure + trip.OutboundMinutes + trip.ServiceMinutes + trip.ReturnMinutes);
                SlackMinutes = pickup - ReturnMinute;
                ProfitGrosz = trip.RevenueGrosz - trip.CostGrosz;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Option> Options { get; }
            public Option? Selected { get; }
            public bool Wait => !Selected.HasValue;

            internal Plan(Option[] options, Option? selected)
            {
                Options = Array.AsReadOnly(options);
                Selected = selected;
            }
        }

        // Brak planu oznacza brak zgodności lub deklaracji. Błędne dane zgłaszamy wyjątkiem.
        public static (CargoFit.Verdict Verdict, Plan Plan) Evaluate(CargoFit.Feature? declared,
            long departureMinute, long earliestPickupMinute, IReadOnlyList<Detour> detours)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (departureMinute < 0) throw new ArgumentOutOfRangeException(nameof(departureMinute));
            if (earliestPickupMinute < departureMinute)
                throw new ArgumentOutOfRangeException(nameof(earliestPickupMinute));
            if (detours == null) throw new ArgumentNullException(nameof(detours));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var options = new Option[detours.Count];
            Option? best = null;
            for (int i = 0; i < options.Length; i++)
            {
                var trip = detours[i];
                if (string.IsNullOrWhiteSpace(trip.Id) || !ids.Add(trip.Id))
                    throw new ArgumentException("Wymagane unikalne, niepuste ID objazdu.", nameof(detours));
                if (trip.OutboundMinutes < 0 || trip.ServiceMinutes < 0 || trip.ReturnMinutes < 0 ||
                    trip.RevenueGrosz < 0 || trip.CostGrosz < 0)
                    throw new ArgumentOutOfRangeException(nameof(detours), trip.Id, "Ujemny czas lub kwota.");

                var option = new Option(trip, departureMinute, earliestPickupMinute);
                options[i] = option;
                if (!option.Feasible || option.ProfitGrosz <= 0) continue;
                if (!best.HasValue || option.ProfitGrosz > best.Value.ProfitGrosz ||
                    (option.ProfitGrosz == best.Value.ProfitGrosz &&
                     string.CompareOrdinal(option.Id, best.Value.Id) < 0))
                    best = option;
            }
            return (verdict, new Plan(options, best));
        }
    }
}
