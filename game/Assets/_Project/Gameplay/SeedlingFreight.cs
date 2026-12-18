using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingFreight
    {
        public readonly struct Tariff
        {
            public readonly long BaseGrosze, FreeMinutes, UnitMinutes, UnitGrosze;

            public Tariff(long baseGrosze, long freeMinutes, long unitMinutes, long unitGrosze)
            {
                BaseGrosze = baseGrosze;
                FreeMinutes = freeMinutes;
                UnitMinutes = unitMinutes;
                UnitGrosze = unitGrosze;
            }
        }

        public readonly struct Stop
        {
            // Identyfikator zdarzenia, także przy ponownej wizycie w tym samym miejscu.
            public readonly string Id;
            public readonly long DurationMinutes;

            public Stop(string id, long durationMinutes)
            {
                Id = id;
                DurationMinutes = durationMinutes;
            }
        }

        public sealed class Offer
        {
            public long BaseGrosze { get; }
            public long WaitingGrosze { get; }
            public long TotalGrosze { get; }
            public IReadOnlyList<(string Id, long Units, long Grosze)> Charges { get; }

            internal Offer(long basis, long waiting, (string, long, long)[] charges)
            {
                BaseGrosze = basis;
                WaitingGrosze = waiting;
                TotalGrosze = checked(basis + waiting);
                Charges = Array.AsReadOnly(charges);
            }
        }

        // Brak dopasowania wyklucza ofertę. Błędy danych i przekroczenie zakresu
        // zgłaszamy osobno jako ArgumentException i OverflowException.
        public static (CargoFit.Verdict Status, Offer Result) Quote(
            CargoFit.Feature? declared, Tariff tariff, IReadOnlyList<Stop> stops)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stops == null) throw new ArgumentNullException(nameof(stops));
            if (tariff.BaseGrosze < 0 || tariff.FreeMinutes < 0 ||
                tariff.UnitMinutes <= 0 || tariff.UnitGrosze < 0)
                throw new ArgumentOutOfRangeException(nameof(tariff));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var charges = new (string, long, long)[stops.Count];
            long waiting = 0;
            for (int i = 0; i < charges.Length; i++)
            {
                Stop stop = stops[i];
                if (string.IsNullOrWhiteSpace(stop.Id) || !ids.Add(stop.Id))
                    throw new ArgumentException("Brak lub powtórzenie ID postoju.", nameof(stops));
                if (stop.DurationMinutes < 0)
                    throw new ArgumentOutOfRangeException(nameof(stops));

                long paid = stop.DurationMinutes - tariff.FreeMinutes;
                long units = paid <= 0 ? 0 : 1 + (paid - 1) / tariff.UnitMinutes;
                long fee = checked(units * tariff.UnitGrosze);
                waiting = checked(waiting + fee);
                charges[i] = (stop.Id, units, fee);
            }
            return (fit.Status, new Offer(tariff.BaseGrosze, waiting, charges));
        }
    }
}
