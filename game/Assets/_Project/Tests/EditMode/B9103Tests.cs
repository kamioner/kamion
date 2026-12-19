using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.EventHireCases;

namespace Game.Tests.EditMode
{
    // B-9103. All example quantities are WORKING_VALUE (fictional scenario data), unit: sztuki.
    public sealed class B9103Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static CaseModel[] Models(params CaseModel[] models) => models;

        private static DemandLine[] Demand(params DemandLine[] lines) => lines;

        [Test]
        public void TypicalRunReportsExactCasesAndFreeSlotsPerModel()
        {
            var models = Models(new CaseModel("KRZ-120", 12), new CaseModel("KRZ-40", 4));
            var demand = Demand(
                new DemandLine("KRZ-120", 25),
                new DemandLine("KRZ-40", 9),
                new DemandLine("KRZ-120", 5));

            var (fit, result) = Calculate(Pallets, models, demand);
            Assert.AreEqual(CargoFit.Verdict.Compatible, fit);
            Assert.IsNotNull(result);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(2, result.Plans.Count);

            // Kolejność zdarzeń: KRZ-120 pierwszy, bo wystąpił jako pierwszy.
            var big = result.Plans[0];
            Assert.AreEqual("KRZ-120", big.ModelId);
            Assert.AreEqual(30, big.Items);       // 25 + 5
            Assert.AreEqual(12, big.Capacity);
            Assert.AreEqual(3, big.Cases);        // ceil(30/12) = 3
            Assert.AreEqual(6, big.FreeSlots);    // 3*12 - 30

            var small = result.Plans[1];
            Assert.AreEqual("KRZ-40", small.ModelId);
            Assert.AreEqual(9, small.Items);
            Assert.AreEqual(4, small.Capacity);
            Assert.AreEqual(3, small.Cases);      // ceil(9/4) = 3
            Assert.AreEqual(3, small.FreeSlots);  // 3*4 - 9

            Assert.AreEqual(6, result.TotalCases);
            Assert.AreEqual(9, result.TotalFreeSlots);
        }

        [Test]
        public void TwoDifferentModelsHalfCaseEachNeedTwoCases()
        {
            // Granica: dwa różne modele po pół skrzyni wymagają dwóch skrzyń.
            var models = Models(new CaseModel("A", 10), new CaseModel("B", 10));
            var demand = Demand(new DemandLine("A", 5), new DemandLine("B", 5));

            var result = Calculate(Pallets, models, demand).Result;
            Assert.AreEqual(Status.Complete, result.State);
            Assert.AreEqual(2, result.Plans.Count);
            Assert.AreEqual(2, result.TotalCases);
            Assert.AreEqual(5, result.Plans[0].FreeSlots);
            Assert.AreEqual(5, result.Plans[1].FreeSlots);
            Assert.AreEqual(10, result.TotalFreeSlots);

            // Ten sam model rozbity na dwie linie ląduje w jednej skrzyni.
            var sameModel = Demand(new DemandLine("A", 5), new DemandLine("A", 5));
            var single = Calculate(Pallets, models, sameModel).Result;
            Assert.AreEqual(2, single.Plans.Count); // A (z zapotrzebowaniem) + B (bez, po ID ordinal)
            Assert.AreEqual("A", single.Plans[0].ModelId);
            Assert.AreEqual(1, single.Plans[0].Cases);
            Assert.AreEqual(0, single.Plans[0].FreeSlots);
            Assert.AreEqual(1, single.TotalCases);
        }

        [Test]
        public void AllThreeCargoFitVerdictsReturnVerdictWithoutResult()
        {
            var models = Models(new CaseModel("A", 10));
            var demand = Demand(new DemandLine("A", 5));

            var unknownNull = Calculate(null, models, demand);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Fit);
            Assert.IsNull(unknownNull.Result);

            var unknownBit = Calculate((CargoFit.Feature)8, models, demand);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBit.Fit);
            Assert.IsNull(unknownBit.Result);

            var incompatible = Calculate(CargoFit.Feature.None, models, demand);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.IsNull(incompatible.Result);

            // Werdykt liczony przed walidacją danych — błędne dane nie zmieniają werdyktu.
            var unknownFirst = Calculate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownFirst.Fit);
            Assert.IsNull(unknownFirst.Result);
        }

        [Test]
        public void InvalidDataIsNotNoSolution()
        {
            var models = Models(new CaseModel("A", 10), new CaseModel("B", 4));
            var demand = Demand(new DemandLine("A", 5));

            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, null, demand).Result.State);
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, models, null).Result.State);

            // Zakresy i odwołania.
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, Models(new CaseModel("A", 0)), demand).Result.State);
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, Models(new CaseModel("A", -3)), demand).Result.State);
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, Models(new CaseModel("", 10)), demand).Result.State);
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, models, Demand(new DemandLine("A", -1))).Result.State);
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, models, Demand(new DemandLine("C", 1))).Result.State);
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, models, Demand(new DemandLine(null, 1))).Result.State);

            // Duplikaty definicji modeli.
            Assert.AreEqual(Status.InvalidData,
                Calculate(Pallets, Models(new CaseModel("A", 10), new CaseModel("A", 4)), demand).Result.State);

            // Przepełnienie sumy sztuk po modelu.
            var overflow = Demand(new DemandLine("A", long.MaxValue), new DemandLine("A", 1));
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, models, overflow).Result.State);
        }

        [Test]
        public void ZeroDemandIsNoSolutionNotInvalidData()
        {
            var models = Models(new CaseModel("A", 10));
            var result = Calculate(Pallets, models, Demand(new DemandLine("A", 0))).Result;
            Assert.AreEqual(Status.NoSolution, result.State);
            Assert.AreEqual(1, result.Plans.Count);
            Assert.AreEqual(0, result.Plans[0].Cases);
            Assert.AreEqual(0, result.Plans[0].FreeSlots);
            Assert.AreEqual(0, result.TotalCases);

            var empty = Calculate(Pallets, models, Demand()).Result;
            Assert.AreEqual(Status.NoSolution, empty.State);
            Assert.AreEqual(1, empty.Plans.Count); // model bez zapotrzebowania, po ID ordinal
            Assert.AreEqual("A", empty.Plans[0].ModelId);
        }

        [Test]
        public void RepeatIsDeterministicAndInputIsNotMutated()
        {
            var models = Models(new CaseModel("B", 6), new CaseModel("A", 10));
            var demand = Demand(new DemandLine("B", 7), new DemandLine("A", 3), new DemandLine("B", 1));
            int modelCount = models.Length;
            int demandCount = demand.Length;

            var first = Calculate(Pallets, models, demand);
            var second = Calculate(Pallets, models, demand);

            Assert.AreEqual(first.Fit, second.Fit);
            Assert.AreEqual(first.Result.State, second.Result.State);
            Assert.AreEqual(first.Result.TotalCases, second.Result.TotalCases);
            Assert.AreEqual(first.Result.TotalFreeSlots, second.Result.TotalFreeSlots);
            Assert.AreEqual(first.Result.Plans.Count, second.Result.Plans.Count);
            for (int i = 0; i < first.Result.Plans.Count; i++)
            {
                Assert.AreEqual(first.Result.Plans[i].ModelId, second.Result.Plans[i].ModelId);
                Assert.AreEqual(first.Result.Plans[i].Cases, second.Result.Plans[i].Cases);
                Assert.AreEqual(first.Result.Plans[i].FreeSlots, second.Result.Plans[i].FreeSlots);
            }

            // Kolejność zdarzeń: B przed A (oba modele mają zapotrzebowanie).
            Assert.AreEqual(2, first.Result.Plans.Count);
            Assert.AreEqual("B", first.Result.Plans[0].ModelId);
            Assert.AreEqual(8, first.Result.Plans[0].Items);   // 7 + 1
            Assert.AreEqual(2, first.Result.Plans[0].Cases);   // ceil(8/6)
            Assert.AreEqual(4, first.Result.Plans[0].FreeSlots);
            Assert.AreEqual("A", first.Result.Plans[1].ModelId);
            Assert.AreEqual(1, first.Result.Plans[1].Cases);
            Assert.AreEqual(7, first.Result.Plans[1].FreeSlots);

            // Wejście niezmienione.
            Assert.AreEqual(modelCount, models.Length);
            Assert.AreEqual(demandCount, demand.Length);
            Assert.AreEqual("B", models[0].Id);
            Assert.AreEqual(6, models[0].Capacity);
            Assert.AreEqual("A", models[1].Id);
            Assert.AreEqual(10, models[1].Capacity);
            Assert.AreEqual("B", demand[0].ModelId);
            Assert.AreEqual(7, demand[0].Quantity);
            Assert.AreEqual("A", demand[1].ModelId);
            Assert.AreEqual(3, demand[1].Quantity);
            Assert.AreEqual("B", demand[2].ModelId);
            Assert.AreEqual(1, demand[2].Quantity);
        }

        [Test]
        public void UntouchedModelsAreAppendedByIdOrdinal()
        {
            var models = Models(new CaseModel("M-C", 5), new CaseModel("M-A", 5), new CaseModel("M-B", 5));
            var demand = Demand(new DemandLine("M-B", 2));

            var result = Calculate(Pallets, models, demand).Result;
            Assert.AreEqual(3, result.Plans.Count);
            Assert.AreEqual("M-B", result.Plans[0].ModelId); // kolejność zdarzeń
            Assert.AreEqual("M-A", result.Plans[1].ModelId); // reszta po ID ordinal
            Assert.AreEqual("M-C", result.Plans[2].ModelId);
            Assert.AreEqual(0, result.Plans[1].Items);
            Assert.AreEqual(0, result.Plans[1].Cases);
            Assert.AreEqual(0, result.Plans[2].FreeSlots);
        }

        [Test]
        public void LimitsDoNotOverflow()
        {
            // Pojemność 1: tyle skrzyń co sztuk, bez przepełnienia.
            var max = Calculate(Pallets, Models(new CaseModel("MAX", 1)),
                Demand(new DemandLine("MAX", long.MaxValue))).Result;
            Assert.AreEqual(Status.Complete, max.State);
            Assert.AreEqual(1, max.Plans.Count);
            Assert.AreEqual(long.MaxValue, max.Plans[0].Cases);
            Assert.AreEqual(0, max.Plans[0].FreeSlots);
            Assert.AreEqual(long.MaxValue, max.TotalCases);

            // Pojemność MaxValue: jedna skrzynia mieści wszystko.
            var big = Calculate(Pallets, Models(new CaseModel("BIG", long.MaxValue)),
                Demand(new DemandLine("BIG", long.MaxValue))).Result;
            Assert.AreEqual(Status.Complete, big.State);
            Assert.AreEqual(1, big.Plans[0].Cases);
            Assert.AreEqual(0, big.Plans[0].FreeSlots);

            // Suma sztuk ponad long.MaxValue to błędne dane, nie przepełnienie.
            var both = Models(new CaseModel("MAX", 1), new CaseModel("BIG", long.MaxValue));
            var overflowTotals = Demand(new DemandLine("MAX", long.MaxValue), new DemandLine("BIG", long.MaxValue));
            Assert.AreEqual(Status.InvalidData, Calculate(Pallets, both, overflowTotals).Result.State);
        }
    }
}
