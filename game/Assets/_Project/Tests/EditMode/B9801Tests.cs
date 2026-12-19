using System;
using Game.Gameplay;
using NUnit.Framework;
using Antenna = Game.Gameplay.VolleyballNetKits.Antenna;
using Kit = Game.Gameplay.VolleyballNetKits.Kit;
using Net = Game.Gameplay.VolleyballNetKits.Net;
using Status = Game.Gameplay.VolleyballNetKits.Status;
using WidthClass = Game.Gameplay.VolleyballNetKits.WidthClass;

namespace Game.Tests.EditMode
{
    // Fictional Podlasie volleyball tournament stock (WORKING_VALUE). Lengths in mm.
    public sealed class B9801Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static WidthClass[] TypicalClasses() => new[]
        {
            new WidthClass("youth", 8500, 1),
            new WidthClass("std", 9500, 2)
        };

        private static Net[] TypicalNets() => new[]
        {
            new Net("N-s3", "std", true),
            new Net("N-y1", "youth", true),
            new Net("N-s1", "std", true),
            new Net("N-sX", "std", false),
            new Net("N-yX", "youth", false),
            new Net("N-s2", "std", true)
        };

        private static Antenna[] TypicalAntennas() => new[]
        {
            new Antenna("A-7", true),
            new Antenna("A-3", true),
            new Antenna("A-1", true),
            new Antenna("A-X", false),
            new Antenna("A-5", true),
            new Antenna("A-2", true),
            new Antenna("A-6", true),
            new Antenna("A-4", true)
        };

        [Test]
        public void TypicalTournamentStockFormsKitsAndLeavesSpares()
        {
            var result = VolleyballNetKits.Evaluate(
                Pallets, TypicalClasses(), TypicalNets(), TypicalAntennas());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasInventory);
            Assert.AreEqual(0, result.MissingFeatures.Count);
            Assert.AreEqual(3L, result.TotalRequiredCourts);
            Assert.AreEqual(6L, result.TotalRequiredAntennas);
            Assert.AreEqual(4L, result.TotalServiceableNets);
            Assert.AreEqual(7L, result.TotalServiceableAntennas);
            Assert.AreEqual(3L, result.TotalKits);
            Assert.AreEqual(0L, result.TotalMissingKits);
            Assert.AreEqual(0L, result.TotalMissingAntennas);
            Assert.AreEqual(2, result.ByWidthClass.Count);

            Assert.AreEqual("std", result.ByWidthClass[0].WidthClassId);
            Assert.AreEqual(9500, result.ByWidthClass[0].WidthMm);
            Assert.AreEqual(2L, result.ByWidthClass[0].RequiredCourts);
            Assert.AreEqual(3L, result.ByWidthClass[0].ServiceableNets);
            Assert.AreEqual(2L, result.ByWidthClass[0].Kits);
            Assert.AreEqual(1L, result.ByWidthClass[0].LooseNets);
            Assert.AreEqual(0L, result.ByWidthClass[0].MissingKits);
            Assert.AreEqual(0L, result.ByWidthClass[0].MissingNets);
            CollectionAssert.AreEqual(new[] { "N-s3" }, result.ByWidthClass[0].LooseNetIds);

            Assert.AreEqual("youth", result.ByWidthClass[1].WidthClassId);
            Assert.AreEqual(8500, result.ByWidthClass[1].WidthMm);
            Assert.AreEqual(1L, result.ByWidthClass[1].RequiredCourts);
            Assert.AreEqual(1L, result.ByWidthClass[1].ServiceableNets);
            Assert.AreEqual(1L, result.ByWidthClass[1].Kits);
            Assert.AreEqual(0L, result.ByWidthClass[1].LooseNets);
            Assert.AreEqual(0L, result.ByWidthClass[1].MissingKits);
            Assert.AreEqual(0L, result.ByWidthClass[1].MissingNets);
            Assert.AreEqual(0, result.ByWidthClass[1].LooseNetIds.Count);

            CollectionAssert.AreEqual(
                new[]
                {
                    new Kit("std", "N-s1", "A-1", "A-2"),
                    new Kit("std", "N-s2", "A-3", "A-4"),
                    new Kit("youth", "N-y1", "A-5", "A-6")
                },
                result.Kits);
            CollectionAssert.AreEqual(new[] { "N-s3" }, result.LooseNetIds);
            CollectionAssert.AreEqual(new[] { "A-7" }, result.LooseAntennaIds);
            Assert.AreEqual(result.TotalServiceableNets, result.TotalKits + result.LooseNetIds.Count);
            Assert.AreEqual(
                result.TotalServiceableAntennas,
                result.TotalKits * 2L + result.LooseAntennaIds.Count);
        }

        [Test]
        public void BoundaryOneNetAndOneAntennaDoNotFormKit()
        {
            var classes = new[] { new WidthClass("std", 9500, 1) };
            var nets = new[] { new Net("N-1", "std", true) };
            var antennas = new[] { new Antenna("A-1", true) };

            var result = VolleyballNetKits.Evaluate(Pallets, classes, nets, antennas);

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasInventory);
            Assert.AreEqual(0L, result.TotalKits);
            Assert.AreEqual(1L, result.TotalMissingKits);
            Assert.AreEqual(1L, result.TotalMissingAntennas);
            Assert.AreEqual(0, result.Kits.Count);
            Assert.AreEqual(0L, result.ByWidthClass[0].MissingNets);
            Assert.AreEqual(1L, result.ByWidthClass[0].MissingKits);
            Assert.AreEqual(1L, result.ByWidthClass[0].LooseNets);
            CollectionAssert.AreEqual(new[] { "N-1" }, result.LooseNetIds);
            CollectionAssert.AreEqual(new[] { "A-1" }, result.LooseAntennaIds);
        }

        [Test]
        public void SpareNetDoesNotStarveAnotherRequiredClass()
        {
            var classes = new[]
            {
                new WidthClass("alpha", 9500, 1),
                new WidthClass("beta", 9000, 1)
            };
            var nets = new[]
            {
                new Net("N-a2", "alpha", true),
                new Net("N-b1", "beta", true),
                new Net("N-a1", "alpha", true)
            };
            var enough = new[]
            {
                new Antenna("A-1", true),
                new Antenna("A-2", true),
                new Antenna("A-3", true),
                new Antenna("A-4", true)
            };

            var complete = VolleyballNetKits.Evaluate(Pallets, classes, nets, enough);
            Assert.AreEqual(Status.Complete, complete.State);
            Assert.AreEqual(2L, complete.TotalKits);
            Assert.AreEqual(0L, complete.TotalMissingKits);
            CollectionAssert.AreEqual(
                new[]
                {
                    new Kit("alpha", "N-a1", "A-1", "A-2"),
                    new Kit("beta", "N-b1", "A-3", "A-4")
                },
                complete.Kits);
            CollectionAssert.AreEqual(new[] { "N-a2" }, complete.LooseNetIds);
            Assert.AreEqual(0, complete.LooseAntennaIds.Count);

            var shortAntennas = new[]
            {
                new Antenna("A-1", true),
                new Antenna("A-2", true),
                new Antenna("A-3", true)
            };
            var shortage = VolleyballNetKits.Evaluate(Pallets, classes, nets, shortAntennas);
            Assert.AreEqual(Status.Shortage, shortage.State);
            Assert.AreEqual(1L, shortage.TotalKits);
            Assert.AreEqual(1L, shortage.TotalMissingKits);
            Assert.AreEqual(1L, shortage.TotalMissingAntennas);
            CollectionAssert.AreEqual(
                new[] { new Kit("alpha", "N-a1", "A-1", "A-2") },
                shortage.Kits);
            CollectionAssert.AreEqual(new[] { "N-a2", "N-b1" }, shortage.LooseNetIds);
            CollectionAssert.AreEqual(new[] { "A-3" }, shortage.LooseAntennaIds);
        }

        [Test]
        public void SurplusPairsAndEmptyCatalogAreComplete()
        {
            var classes = new[] { new WidthClass("std", 9500, 1) };
            var nets = new[] { new Net("N-2", "std", true), new Net("N-1", "std", true) };
            var antennas = new[]
            {
                new Antenna("A-4", true),
                new Antenna("A-2", true),
                new Antenna("A-1", true),
                new Antenna("A-3", true)
            };

            var surplus = VolleyballNetKits.Evaluate(Pallets, classes, nets, antennas);
            Assert.AreEqual(Status.Complete, surplus.State);
            Assert.AreEqual(2L, surplus.TotalKits);
            Assert.AreEqual(0, surplus.LooseNetIds.Count);
            Assert.AreEqual(0, surplus.LooseAntennaIds.Count);
            CollectionAssert.AreEqual(
                new[]
                {
                    new Kit("std", "N-1", "A-1", "A-2"),
                    new Kit("std", "N-2", "A-3", "A-4")
                },
                surplus.Kits);

            var empty = VolleyballNetKits.Evaluate(
                Pallets, new WidthClass[0], new Net[0], new Antenna[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.IsTrue(empty.HasInventory);
            Assert.AreEqual(0L, empty.TotalKits);
            Assert.AreEqual(0L, empty.TotalMissingKits);
            Assert.AreEqual(0, empty.ByWidthClass.Count);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var classes = TypicalClasses();
            var nets = TypicalNets();
            var antennas = TypicalAntennas();

            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, null, nets, antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, classes, null, antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, classes, nets, null).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets,
                    new[] { new WidthClass(" ", 9500, 1) }, nets, antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets,
                    new[] { new WidthClass("std ", 9500, 1) }, nets, antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets,
                    new[] { new WidthClass("std", 0, 1) },
                    new[] { new Net("N-1", "std", true) },
                    new[] { new Antenna("A-1", true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets,
                    new[] { new WidthClass("std", 9500, -1) },
                    new[] { new Net("N-1", "std", true) },
                    new[] { new Antenna("A-1", true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets,
                    new[] { new WidthClass("std", 9500, 1), new WidthClass("std", 9500, 1) },
                    nets, antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, classes,
                    new[] { new Net("N-1", "std", true), new Net("N-1", "youth", false) },
                    antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, classes,
                    new[] { new Net("N-1", "ghost", false) },
                    antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, classes,
                    new[] { new Net(" N-1", "std", true) },
                    antennas).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, classes, nets,
                    new[] { new Antenna("A-1", true), new Antenna("A-1", false) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets, classes, nets,
                    new[] { new Antenna("A-1 ", true) }).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets,
                    new[]
                    {
                        new WidthClass("a", 9500, long.MaxValue / 2L + 1L)
                    },
                    new Net[0], new Antenna[0]).State);
            Assert.AreEqual(Status.InvalidData,
                VolleyballNetKits.Evaluate(Pallets,
                    new[]
                    {
                        new WidthClass("a", 9500, long.MaxValue),
                        new WidthClass("b", 9500, 1L)
                    },
                    new Net[0], new Antenna[0]).State);
            Assert.IsFalse(VolleyballNetKits.Evaluate(Pallets, null, nets, antennas).HasInventory);
        }

        [Test]
        public void CargoFitVerdictsGateEvaluation()
        {
            var unknown = VolleyballNetKits.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Status.Unknown, unknown.State);
            Assert.IsFalse(unknown.HasInventory);
            Assert.AreEqual(0, unknown.Kits.Count);
            Assert.AreEqual(0, unknown.MissingFeatures.Count);

            var unknownBits = VolleyballNetKits.Evaluate(
                (CargoFit.Feature)8, TypicalClasses(), TypicalNets(), TypicalAntennas());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasInventory);

            var none = VolleyballNetKits.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, none.Verdict);
            Assert.AreEqual(Status.Incompatible, none.State);
            Assert.IsFalse(none.HasInventory);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, none.MissingFeatures);

            var wrongFeature = VolleyballNetKits.Evaluate(
                CargoFit.Feature.Refrigeration, TypicalClasses(), TypicalNets(), TypicalAntennas());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, wrongFeature.Verdict);
            Assert.AreEqual(Status.Incompatible, wrongFeature.State);
            Assert.IsFalse(wrongFeature.HasInventory);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, wrongFeature.MissingFeatures);

            var compatibleExtra = VolleyballNetKits.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration,
                TypicalClasses(), TypicalNets(), TypicalAntennas());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.AreEqual(3L, compatibleExtra.TotalKits);
        }

        [Test]
        public void RepeatsWithoutMutatingInputAndUsesOrdinalOrder()
        {
            var classes = TypicalClasses();
            var nets = TypicalNets();
            var antennas = TypicalAntennas();
            var originalClasses = (WidthClass[])classes.Clone();
            var originalNets = (Net[])nets.Clone();
            var originalAntennas = (Antenna[])antennas.Clone();

            var first = VolleyballNetKits.Evaluate(Pallets, classes, nets, antennas);
            var second = VolleyballNetKits.Evaluate(Pallets, classes, nets, antennas);

            var revClasses = (WidthClass[])classes.Clone();
            var revNets = (Net[])nets.Clone();
            var revAntennas = (Antenna[])antennas.Clone();
            Array.Reverse(revClasses);
            Array.Reverse(revNets);
            Array.Reverse(revAntennas);
            var third = VolleyballNetKits.Evaluate(Pallets, revClasses, revNets, revAntennas);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalKits, second.TotalKits);
            CollectionAssert.AreEqual(first.Kits, second.Kits);
            CollectionAssert.AreEqual(first.Kits, third.Kits);
            CollectionAssert.AreEqual(first.LooseNetIds, third.LooseNetIds);
            CollectionAssert.AreEqual(first.LooseAntennaIds, third.LooseAntennaIds);
            CollectionAssert.AreEqual(originalClasses, classes);
            CollectionAssert.AreEqual(originalNets, nets);
            CollectionAssert.AreEqual(originalAntennas, antennas);

            var ordinal = VolleyballNetKits.Evaluate(
                Pallets,
                new[] { new WidthClass("std", 9500, 1) },
                new[] { new Net("n-1", "std", true), new Net("N-1", "std", true) },
                new[]
                {
                    new Antenna("a-1", true),
                    new Antenna("B-1", true),
                    new Antenna("A-1", true)
                });
            CollectionAssert.AreEqual(
                new[] { new Kit("std", "N-1", "A-1", "B-1") },
                ordinal.Kits);
            CollectionAssert.AreEqual(new[] { "n-1" }, ordinal.LooseNetIds);
            CollectionAssert.AreEqual(new[] { "a-1" }, ordinal.LooseAntennaIds);
        }

        [Test]
        public void DamagedItemsAreExcludedFromCountingAndPairing()
        {
            var classes = new[] { new WidthClass("std", 9500, 1) };

            var badAntennas = VolleyballNetKits.Evaluate(
                Pallets,
                classes,
                new[] { new Net("N-ok", "std", true) },
                new[] { new Antenna("A-b1", false), new Antenna("A-b2", false) });
            Assert.AreEqual(Status.Shortage, badAntennas.State);
            Assert.AreEqual(0L, badAntennas.TotalServiceableAntennas);
            Assert.AreEqual(1L, badAntennas.TotalServiceableNets);
            Assert.AreEqual(0L, badAntennas.TotalKits);
            Assert.AreEqual(1L, badAntennas.TotalMissingKits);
            Assert.AreEqual(2L, badAntennas.TotalMissingAntennas);
            Assert.AreEqual(0L, badAntennas.ByWidthClass[0].MissingNets);
            CollectionAssert.AreEqual(new[] { "N-ok" }, badAntennas.LooseNetIds);
            Assert.AreEqual(0, badAntennas.LooseAntennaIds.Count);

            var badNets = VolleyballNetKits.Evaluate(
                Pallets,
                classes,
                new[] { new Net("N-bad", "std", false) },
                new[] { new Antenna("A-1", true), new Antenna("A-2", true) });
            Assert.AreEqual(Status.Shortage, badNets.State);
            Assert.AreEqual(0L, badNets.TotalServiceableNets);
            Assert.AreEqual(2L, badNets.TotalServiceableAntennas);
            Assert.AreEqual(0L, badNets.TotalKits);
            Assert.AreEqual(1L, badNets.TotalMissingKits);
            Assert.AreEqual(0L, badNets.TotalMissingAntennas);
            Assert.AreEqual(1L, badNets.ByWidthClass[0].MissingNets);
            Assert.AreEqual(0, badNets.LooseNetIds.Count);
            CollectionAssert.AreEqual(new[] { "A-1", "A-2" }, badNets.LooseAntennaIds);
        }
    }
}
