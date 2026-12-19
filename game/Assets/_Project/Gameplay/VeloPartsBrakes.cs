using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Gameplay
{
    public static class VeloPartsBrakes
    {
        public readonly struct Model
        {
            public readonly string Id, Front, Rear;

            public Model(string id, string front, string rear)
            {
                Id = id;
                Front = front;
                Rear = rear;
            }
        }

        public readonly struct Stock
        {
            public readonly string Code;
            public readonly long Pairs;

            public Stock(string code, long pairs)
            {
                Code = code;
                Pairs = pairs;
            }
        }

        public readonly struct Repair
        {
            public readonly string Id, ModelId;

            public Repair(string id, string modelId)
            {
                Id = id;
                ModelId = modelId;
            }
        }

        public sealed class Result
        {
            public IReadOnlyList<string> ServedIds { get; }
            public IReadOnlyDictionary<string, long> Remaining { get; }

            internal Result(List<string> served, SortedDictionary<string, long> remaining)
            {
                ServedIds = served.AsReadOnly();
                Remaining = new ReadOnlyDictionary<string, long>(remaining);
            }
        }

        // Brak pozycji magazynowej oznacza zero par. Wynik zawiera wszystkie
        // pozycje wejściowe, także wyczerpane i nieużywane.
        public static (CargoFit.Verdict Status, Result Result) Reserve(
            CargoFit.Feature? declared, IReadOnlyList<Model> models,
            IReadOnlyList<Stock> stock, IReadOnlyList<Repair> repairs)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (models == null) throw new ArgumentNullException(nameof(models));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (repairs == null) throw new ArgumentNullException(nameof(repairs));

            var catalog = new Dictionary<string, Model>(StringComparer.Ordinal);
            foreach (var model in models)
            {
                ValidateId(model.Id, nameof(models));
                ValidateId(model.Front, nameof(models));
                ValidateId(model.Rear, nameof(models));
                catalog.Add(model.Id, model);
            }

            var remaining = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var item in stock)
            {
                ValidateId(item.Code, nameof(stock));
                if (item.Pairs < 0) throw new ArgumentOutOfRangeException(nameof(stock));
                remaining.Add(item.Code, item.Pairs);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var served = new List<string>();
            foreach (var repair in repairs)
            {
                ValidateId(repair.Id, nameof(repairs));
                ValidateId(repair.ModelId, nameof(repairs));
                if (!seen.Add(repair.Id))
                    throw new ArgumentException("Powtórzone ID naprawy.", nameof(repairs));
                if (!catalog.TryGetValue(repair.ModelId, out var model))
                    throw new ArgumentException("Nieznany model.", nameof(repairs));

                remaining.TryGetValue(model.Front, out long front);
                remaining.TryGetValue(model.Rear, out long rear);
                if (front < 1 || rear < (model.Front == model.Rear ? 2 : 1))
                    continue;

                // Oba odjęcia są bezpieczne również dla wspólnego kodu.
                remaining[model.Front]--;
                remaining[model.Rear]--;
                served.Add(repair.Id);
            }

            return (fit.Status, new Result(served, remaining));
        }

        private static void ValidateId(string id, string parameter)
        {
            if (string.IsNullOrWhiteSpace(id) || id != id.Trim())
                throw new ArgumentException("Niepoprawny identyfikator.", parameter);
        }
    }
}
