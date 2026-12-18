using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class SeedlingReplant
    {
        public readonly struct Shortage
        {
            public readonly string SpeciesId;
            public readonly long Missing;
            public readonly long TrayCapacity;

            public Shortage(string speciesId, long missing, long trayCapacity)
            {
                SpeciesId = speciesId;
                Missing = missing;
                TrayCapacity = trayCapacity;
            }
        }

        public readonly struct Trays
        {
            public readonly string SpeciesId;
            public readonly long Full;
            public readonly int Partial;

            internal Trays(Shortage item)
            {
                SpeciesId = item.SpeciesId;
                Full = item.Missing / item.TrayCapacity;
                Partial = item.Missing % item.TrayCapacity == 0 ? 0 : 1;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Trays> BySpecies { get; }
            public long TotalTrays { get; }
            public long MinimumTrips { get; }

            internal Plan(Trays[] rows, long total, long limit)
            {
                BySpecies = Array.AsReadOnly(rows);
                TotalTrays = total;
                MinimumTrips = total == 0 ? 0 : 1 + (total - 1) / limit;
            }
        }

        // Invalid definitions throw. A vehicle without confirmed pallet support has no plan.
        public static (CargoFit.Verdict Verdict, Plan Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Shortage> shortages, long traysPerTruck)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible) return (verdict, null);

            if (shortages == null) throw new ArgumentNullException(nameof(shortages));
            if (traysPerTruck <= 0) throw new ArgumentOutOfRangeException(nameof(traysPerTruck));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var rows = new Trays[shortages.Count];
            long total = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var item = shortages[i];
                if (string.IsNullOrWhiteSpace(item.SpeciesId) || !seen.Add(item.SpeciesId))
                    throw new ArgumentException("Expected a nonblank, unique species ID.", nameof(shortages));
                if (item.Missing < 0 || item.TrayCapacity <= 0)
                    throw new ArgumentOutOfRangeException(nameof(shortages),
                        $"Invalid shortage or tray capacity for {item.SpeciesId}.");

                var row = new Trays(item);
                rows[i] = row;
                total = checked(total + row.Full + row.Partial);
            }

            return (verdict, new Plan(rows, total, traysPerTruck));
        }
    }
}
