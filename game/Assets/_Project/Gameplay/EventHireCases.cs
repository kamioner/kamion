using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9103 EventHireCases — skrzynie na krzesła (wynajem wyposażenia na imprezy):
    // dla każdego modelu minimalna liczba skrzyń i wolne miejsca przy zakazie mieszania
    // modeli w jednej skrzyni. Pojemność skrzyni zależy od modelu.
    // Jednostka: sztuki (krzesła). Wszystkie przykłady w testach to WORKING_VALUE.
    public static class EventHireCases
    {
        // Definicja modelu skrzyni: pojemność w sztukach na jedną skrzynię (> 0).
        public readonly struct CaseModel
        {
            public readonly string Id;
            public readonly long Capacity;

            public CaseModel(string id, long capacity) => (Id, Capacity) = (id, capacity);
        }

        // Linia zapotrzebowania (zdarzenie dostawy), sztuki danego modelu (>= 0).
        public readonly struct DemandLine
        {
            public readonly string ModelId;
            public readonly long Quantity;

            public DemandLine(string modelId, long quantity) => (ModelId, Quantity) = (modelId, quantity);
        }

        // Plan jednego modelu: minimalna liczba skrzyń i wolne miejsca w nich.
        public readonly struct ModelPlan
        {
            public readonly string ModelId;
            public readonly long Items;
            public readonly long Capacity;
            public readonly long Cases;
            public readonly long FreeSlots;

            public ModelPlan(string modelId, long items, long capacity, long cases, long freeSlots) =>
                (ModelId, Items, Capacity, Cases, FreeSlots) =
                (modelId, items, capacity, cases, freeSlots);
        }

        public enum Status { Unknown, Incompatible, InvalidData, NoSolution, Complete }

        public sealed class Result
        {
            public Status State { get; }
            // Kolejność planów = kolejność pierwszego wystąpienia modelu w zdarzeniach;
            // modele bez zapotrzebowania na końcu, posortowane po ID ordinal.
            public IReadOnlyList<ModelPlan> Plans { get; }
            public long TotalCases { get; }
            public long TotalFreeSlots { get; }

            internal Result(Status state, ModelPlan[] plans, long totalCases, long totalFreeSlots)
            {
                State = state;
                Plans = plans ?? Array.Empty<ModelPlan>();
                TotalCases = totalCases;
                TotalFreeSlots = totalFreeSlots;
            }
        }

        // declared — zadeklarowane możliwości dostawy; tylko odczyt przez
        // CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i
        // Incompatible zwracany jest sam werdykt bez wyniku (Result == null).
        // Wejście nie jest modyfikowane. Przy poprawnych danych (capacity > 0,
        // quantity >= 0) liczba skrzyń = ceil(items / capacity) nie przepełnia long:
        // cases <= items, a wolne miejsca = capacity - items % capacity <= capacity.
        public static (CargoFit.Verdict Fit, Result Result) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<CaseModel> models, IReadOnlyList<DemandLine> demand)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (models == null || demand == null)
                return (CargoFit.Verdict.Compatible, new Result(Status.InvalidData, null, 0, 0));

            // Definicje modeli: duplikaty ID i niedozwolone pojemności odrzucają dane.
            var capacityOf = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var model in models)
            {
                if (string.IsNullOrWhiteSpace(model.Id) || model.Capacity <= 0 ||
                    capacityOf.ContainsKey(model.Id))
                    return (CargoFit.Verdict.Compatible, new Result(Status.InvalidData, null, 0, 0));
                capacityOf.Add(model.Id, model.Capacity);
            }

            // Agregacja zapotrzebowania po modelu z zachowaniem kolejności zdarzeń.
            var order = new List<string>();
            var itemsOf = new Dictionary<string, long>(StringComparer.Ordinal);
            long totalItems = 0;
            foreach (var line in demand)
            {
                if (string.IsNullOrWhiteSpace(line.ModelId) || line.Quantity < 0 ||
                    !capacityOf.ContainsKey(line.ModelId))
                    return (CargoFit.Verdict.Compatible, new Result(Status.InvalidData, null, 0, 0));

                if (!itemsOf.ContainsKey(line.ModelId))
                {
                    itemsOf.Add(line.ModelId, 0);
                    order.Add(line.ModelId);
                }

                long sum = itemsOf[line.ModelId];
                if (line.Quantity > long.MaxValue - sum || line.Quantity > long.MaxValue - totalItems)
                    return (CargoFit.Verdict.Compatible, new Result(Status.InvalidData, null, 0, 0));
                itemsOf[line.ModelId] = sum + line.Quantity;
                totalItems += line.Quantity;
            }

            // Plan: najpierw modele w kolejności zdarzeń, potem reszta po ID ordinal.
            var plans = new List<ModelPlan>(order.Count + capacityOf.Count);
            long totalCases = 0;
            long totalFree = 0;
            foreach (var id in order)
            {
                var plan = MakePlan(id, capacityOf[id], itemsOf[id]);
                if (plan.Cases > long.MaxValue - totalCases || plan.FreeSlots > long.MaxValue - totalFree)
                    return (CargoFit.Verdict.Compatible, new Result(Status.InvalidData, null, 0, 0));
                plans.Add(plan);
                totalCases += plan.Cases;
                totalFree += plan.FreeSlots;
            }

            var rest = new List<string>();
            foreach (var model in models)
                if (!itemsOf.ContainsKey(model.Id))
                    rest.Add(model.Id);
            rest.Sort(StringComparer.Ordinal);
            foreach (var id in rest)
                plans.Add(MakePlan(id, capacityOf[id], 0));

            var state = totalItems == 0 ? Status.NoSolution : Status.Complete;
            return (CargoFit.Verdict.Compatible,
                new Result(state, plans.ToArray(), totalCases, totalFree));
        }

        // Granica: dwa różne modele po pół skrzyni wymagają dwóch skrzyń — każdy
        // model dostaje własne skrzynie, bo mieszanie modeli jest zabronione.
        private static ModelPlan MakePlan(string id, long capacity, long items)
        {
            long remainder = items % capacity;
            long cases = items / capacity + (remainder != 0 ? 1 : 0);
            long freeSlots = remainder != 0 ? capacity - remainder : 0;
            return new ModelPlan(id, items, capacity, cases, freeSlots);
        }
    }
}
