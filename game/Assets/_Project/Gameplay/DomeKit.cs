using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeKit
    {
        public readonly struct Requirement
        {
            public readonly string TypeId;
            public readonly int Count;

            public Requirement(string typeId, int count) => (TypeId, Count) = (typeId, count);
        }

        public readonly struct Station
        {
            public readonly string Id;
            public readonly IReadOnlyList<Requirement> Needs;

            public Station(string id, IReadOnlyList<Requirement> needs) => (Id, Needs) = (id, needs);
        }

        public readonly struct Module
        {
            public readonly string Id;
            public readonly string TypeId;
            public readonly bool Working;

            public Module(string id, string typeId, bool working) =>
                (Id, TypeId, Working) = (id, typeId, working);
        }

        public sealed class Balance
        {
            public IReadOnlyList<Requirement> Deficits { get; }
            public IReadOnlyList<Requirement> Reserve { get; }
            public bool Complete => Deficits.Count == 0;

            internal Balance(List<Requirement> deficits, List<Requirement> reserve)
            {
                Deficits = deficits.AsReadOnly();
                Reserve = reserve.AsReadOnly();
            }
        }

        // Jedno wywołanie obejmuje stanowiska pracujące jednocześnie.
        // Brak zgodności pomija walidację i obliczenia. Niedobór daje poprawny bilans.
        public static (CargoFit.Verdict Status, Balance Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Station> stations, IReadOnlyList<Module> stock)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (stations == null) throw new ArgumentNullException(nameof(stations));
            if (stock == null) throw new ArgumentNullException(nameof(stock));

            var remaining = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var stationIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var station in stations)
            {
                ValidateId(station.Id);
                if (!stationIds.Add(station.Id) || station.Needs == null)
                    throw new ArgumentException("Powtórzone stanowisko lub brak listy wymagań.", nameof(stations));

                var types = new HashSet<string>(StringComparer.Ordinal);
                foreach (var need in station.Needs)
                {
                    ValidateId(need.TypeId);
                    if (!types.Add(need.TypeId))
                        throw new ArgumentException("Powtórzony typ na stanowisku.", nameof(stations));
                    if (need.Count <= 0) throw new ArgumentOutOfRangeException(nameof(need.Count));
                    remaining.TryGetValue(need.TypeId, out int count);
                    remaining[need.TypeId] = checked(count + need.Count);
                }
            }

            var moduleIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var module in stock)
            {
                ValidateId(module.Id);
                ValidateId(module.TypeId);
                if (!moduleIds.Add(module.Id))
                    throw new ArgumentException("Powtórzony egzemplarz.", nameof(stock));
                if (!module.Working) continue;
                remaining.TryGetValue(module.TypeId, out int count);
                remaining[module.TypeId] = checked(count - 1);
            }

            var deficits = new List<Requirement>();
            var reserve = new List<Requirement>();
            foreach (var pair in remaining)
            {
                if (pair.Value > 0) deficits.Add(new Requirement(pair.Key, pair.Value));
                if (pair.Value < 0) reserve.Add(new Requirement(pair.Key, checked(-pair.Value)));
            }
            return (status, new Balance(deficits, reserve));
        }

        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Wymagany identyfikator bez skrajnych spacji.", nameof(id));
        }
    }
}
