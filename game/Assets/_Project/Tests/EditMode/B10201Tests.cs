using Game.Gameplay;
using NUnit.Framework;
using Archer = Game.Gameplay.ArcheryArrowSpine.Archer;
using Arrow = Game.Gameplay.ArcheryArrowSpine.Arrow;
using Status = Game.Gameplay.ArcheryArrowSpine.Status;

namespace Game.Tests.EditMode
{
    // B-10201: fikcyjny scenariusz turnieju łuczniczego na Podlasiu.
    // Sztywność strzał (spine) jako bezwymiarowa ocena z danych (WORKING_VALUE).
    public sealed class B10201Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Archer[] TypicalArchers() => new[]
        {
            new Archer("L-KN", 500L, 600L, 2L),
            new Archer("L-SU", 400L, 500L, 2L),
            new Archer("L-BI", 340L, 400L, 1L)
        };

        private static Arrow[] TypicalArrows() => new[]
        {
            new Arrow("A-su-spare", "L-SU", 450L, true),
            new Arrow("A-kn-high", "L-KN", 601L, true),
            new Arrow("A-su-low", "L-SU", 399L, true),
            new Arrow("A-bi-a", "L-BI", 400L, true),
            new Arrow("A-kn-a", "L-KN", 550L, true),
            new Arrow("A-su-a", "L-SU", 400L, true),
            new Arrow("A-kn-dmg", "L-KN", 540L, false),
            new Arrow("A-su-dmg", "L-SU", 460L, false),
            new Arrow("A-kn-b", "L-KN", 600L, true),
            new Arrow("A-su-b", "L-SU", 500L, true),
            new Arrow("A-bi-out", "L-BI", 339L, true),
            new Arrow("A-su-high", "L-SU", 501L, true)
        };

        [Test]
        public void TypicalScenarioFiltersByArcherAndReportsOutOfRange()
        {
            var result = ArcheryArrowSpine.Evaluate(Pallets, TypicalArchers(), TypicalArrows());

            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(5L, result.TotalRequired);
            Assert.AreEqual(5L, result.TotalAssigned);
            Assert.AreEqual(1L, result.TotalSpare);
            Assert.AreEqual(0L, result.TotalMissing);
            Assert.AreEqual(4L, result.TotalOutOfRange);
            Assert.AreEqual(2L, result.TotalUnserviceableInRange);
            Assert.AreEqual(3, result.ByArcher.Count);
            CollectionAssert.AreEqual(
                new[] { "A-bi-out", "A-kn-high", "A-su-high", "A-su-low" },
                result.OutOfRangeArrowIds);

            var bi = result.ByArcher[0];
            Assert.AreEqual("L-BI", bi.ArcherId);
            Assert.AreEqual(340L, bi.MinSpine);
            Assert.AreEqual(400L, bi.MaxSpine);
            Assert.AreEqual(1L, bi.RequiredArrows);
            Assert.AreEqual(1L, bi.InRangeServiceable);
            Assert.AreEqual(1L, bi.AssignedArrows);
            Assert.AreEqual(0L, bi.SpareArrows);
            Assert.AreEqual(0L, bi.MissingArrows);
            Assert.AreEqual(1L, bi.OutOfRangeArrows);
            Assert.AreEqual(0L, bi.UnserviceableInRangeArrows);
            CollectionAssert.AreEqual(new[] { "A-bi-a" }, bi.AssignedArrowIds);
            Assert.AreEqual(0, bi.SpareArrowIds.Count);
            Assert.AreEqual(0, bi.UnserviceableInRangeArrowIds.Count);
            CollectionAssert.AreEqual(new[] { "A-bi-out" }, bi.OutOfRangeArrowIds);

            var kn = result.ByArcher[1];
            Assert.AreEqual("L-KN", kn.ArcherId);
            Assert.AreEqual(500L, kn.MinSpine);
            Assert.AreEqual(600L, kn.MaxSpine);
            Assert.AreEqual(2L, kn.RequiredArrows);
            Assert.AreEqual(2L, kn.InRangeServiceable);
            Assert.AreEqual(2L, kn.AssignedArrows);
            Assert.AreEqual(0L, kn.SpareArrows);
            Assert.AreEqual(0L, kn.MissingArrows);
            Assert.AreEqual(1L, kn.OutOfRangeArrows);
            Assert.AreEqual(1L, kn.UnserviceableInRangeArrows);
            CollectionAssert.AreEqual(new[] { "A-kn-a", "A-kn-b" }, kn.AssignedArrowIds);
            Assert.AreEqual(0, kn.SpareArrowIds.Count);
            CollectionAssert.AreEqual(new[] { "A-kn-dmg" }, kn.UnserviceableInRangeArrowIds);
            CollectionAssert.AreEqual(new[] { "A-kn-high" }, kn.OutOfRangeArrowIds);

            var su = result.ByArcher[2];
            Assert.AreEqual("L-SU", su.ArcherId);
            Assert.AreEqual(400L, su.MinSpine);
            Assert.AreEqual(500L, su.MaxSpine);
            Assert.AreEqual(2L, su.RequiredArrows);
            Assert.AreEqual(3L, su.InRangeServiceable);
            Assert.AreEqual(2L, su.AssignedArrows);
            Assert.AreEqual(1L, su.SpareArrows);
            Assert.AreEqual(0L, su.MissingArrows);
            Assert.AreEqual(2L, su.OutOfRangeArrows);
            Assert.AreEqual(1L, su.UnserviceableInRangeArrows);
            CollectionAssert.AreEqual(new[] { "A-su-a", "A-su-b" }, su.AssignedArrowIds);
            CollectionAssert.AreEqual(new[] { "A-su-spare" }, su.SpareArrowIds);
            CollectionAssert.AreEqual(new[] { "A-su-dmg" }, su.UnserviceableInRangeArrowIds);
            CollectionAssert.AreEqual(new[] { "A-su-high", "A-su-low" }, su.OutOfRangeArrowIds);
        }

        [Test]
        public void UpperBoundarySpineCoversDemand()
        {
            var result = ArcheryArrowSpine.Evaluate(
                Pallets,
                new[] { new Archer("L-BI", 340L, 400L, 1L) },
                new[]
                {
                    new Arrow("A-below", "L-BI", 339L, true),
                    new Arrow("A-max", "L-BI", 400L, true),
                    new Arrow("A-above", "L-BI", 401L, true)
                });

            Assert.AreEqual(Status.Complete, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(1L, result.TotalAssigned);
            Assert.AreEqual(0L, result.TotalMissing);
            Assert.AreEqual(2L, result.TotalOutOfRange);
            CollectionAssert.AreEqual(new[] { "A-max" }, result.ByArcher[0].AssignedArrowIds);
            CollectionAssert.AreEqual(new[] { "A-above", "A-below" }, result.OutOfRangeArrowIds);

            var lower = ArcheryArrowSpine.Evaluate(
                Pallets,
                new[] { new Archer("L-SU", 400L, 500L, 1L) },
                new[] { new Arrow("A-min", "L-SU", 400L, true) });
            Assert.AreEqual(Status.Complete, lower.State);
            CollectionAssert.AreEqual(new[] { "A-min" }, lower.ByArcher[0].AssignedArrowIds);
            Assert.AreEqual(0, lower.OutOfRangeArrowIds.Count);

            var point = ArcheryArrowSpine.Evaluate(
                Pallets,
                new[] { new Archer("L-KN", 550L, 550L, 1L) },
                new[]
                {
                    new Arrow("P-lo", "L-KN", 549L, true),
                    new Arrow("P-eq", "L-KN", 550L, true),
                    new Arrow("P-hi", "L-KN", 551L, true)
                });
            Assert.AreEqual(Status.Complete, point.State);
            CollectionAssert.AreEqual(new[] { "P-eq" }, point.ByArcher[0].AssignedArrowIds);
            CollectionAssert.AreEqual(new[] { "P-hi", "P-lo" }, point.OutOfRangeArrowIds);
        }

        [Test]
        public void ShortageWhenServiceableInRangeDoNotCoverDemand()
        {
            var result = ArcheryArrowSpine.Evaluate(
                Pallets,
                new[] { new Archer("L-KN", 500L, 600L, 3L) },
                new[]
                {
                    new Arrow("A-ok1", "L-KN", 550L, true),
                    new Arrow("A-ok2", "L-KN", 600L, true),
                    new Arrow("A-dmg", "L-KN", 540L, false),
                    new Arrow("A-out", "L-KN", 601L, true)
                });

            Assert.AreEqual(Status.Shortage, result.State);
            Assert.IsTrue(result.HasResult);
            Assert.AreEqual(3L, result.TotalRequired);
            Assert.AreEqual(2L, result.TotalAssigned);
            Assert.AreEqual(1L, result.TotalMissing);
            Assert.AreEqual(1L, result.TotalOutOfRange);
            Assert.AreEqual(1L, result.TotalUnserviceableInRange);
            CollectionAssert.AreEqual(new[] { "A-ok1", "A-ok2" }, result.ByArcher[0].AssignedArrowIds);
            CollectionAssert.AreEqual(new[] { "A-dmg" }, result.ByArcher[0].UnserviceableInRangeArrowIds);
            CollectionAssert.AreEqual(new[] { "A-out" }, result.ByArcher[0].OutOfRangeArrowIds);
            CollectionAssert.AreEqual(new[] { "A-out" }, result.OutOfRangeArrowIds);
        }

        [Test]
        public void CargoFitVerdictsAreReturnedWithoutResult()
        {
            var unknownNull = ArcheryArrowSpine.Evaluate(null, TypicalArchers(), TypicalArrows());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownNull.Verdict);
            Assert.AreEqual(Status.Unknown, unknownNull.State);
            Assert.IsFalse(unknownNull.HasResult);
            Assert.AreEqual(0, unknownNull.ByArcher.Count);
            Assert.AreEqual(0L, unknownNull.TotalAssigned);
            Assert.AreEqual(0, unknownNull.OutOfRangeArrowIds.Count);

            var unknownBits = ArcheryArrowSpine.Evaluate(
                (CargoFit.Feature)8, TypicalArchers(), TypicalArrows());
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknownBits.Verdict);
            Assert.AreEqual(Status.Unknown, unknownBits.State);
            Assert.IsFalse(unknownBits.HasResult);

            var incompatible = ArcheryArrowSpine.Evaluate(
                CargoFit.Feature.None, TypicalArchers(), TypicalArrows());
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(Status.Incompatible, incompatible.State);
            Assert.IsFalse(incompatible.HasResult);
            CollectionAssert.AreEqual(new[] { CargoFit.Feature.Pallets }, incompatible.MissingFeatures);

            var compatibleExtra = ArcheryArrowSpine.Evaluate(
                Pallets | CargoFit.Feature.Refrigeration, TypicalArchers(), TypicalArrows());
            Assert.AreEqual(CargoFit.Verdict.Compatible, compatibleExtra.Verdict);
            Assert.AreEqual(Status.Complete, compatibleExtra.State);
            Assert.AreEqual(5L, compatibleExtra.TotalAssigned);
        }

        [Test]
        public void RejectsInvalidIdentifiersReferencesRangesAndOverflow()
        {
            var archers = TypicalArchers();
            var arrows = TypicalArrows();

            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets, null, arrows).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets, archers, null).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets,
                    new[] { new Archer(" ", 400L, 500L, 1L) }, new Arrow[0]).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets,
                    new[] { new Archer(" L-SU", 400L, 500L, 1L) }, new Arrow[0]).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets,
                    new[]
                    {
                        new Archer("L-SU", 400L, 500L, 1L),
                        new Archer("L-SU", 400L, 500L, 1L)
                    },
                    new Arrow[0]).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets,
                    new[] { new Archer("L-SU", 500L, 400L, 1L) }, new Arrow[0]).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets,
                    new[] { new Archer("L-SU", -1L, 500L, 1L) }, new Arrow[0]).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets,
                    new[] { new Archer("L-SU", 400L, 500L, -1L) }, new Arrow[0]).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets, archers,
                    new[] { new Arrow("A-x", "L-XX", 450L, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets, archers,
                    new[] { new Arrow("A-x", "L-SU", -5L, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets, archers,
                    new[]
                    {
                        new Arrow("A-dup", "L-SU", 450L, true),
                        new Arrow("A-dup", "L-SU", 460L, true)
                    }).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets, archers,
                    new[] { new Arrow("A-y", "L-SU", 450L, true), new Arrow(" ", "L-SU", 450L, true) }).State);
            Assert.AreEqual(Status.InvalidData,
                ArcheryArrowSpine.Evaluate(Pallets, archers,
                    new[] { new Arrow("A-z", " L-SU", 450L, true) }).State);

            var overflow = ArcheryArrowSpine.Evaluate(
                Pallets,
                new[]
                {
                    new Archer("L-SU", 400L, 500L, long.MaxValue),
                    new Archer("L-KN", 500L, 600L, long.MaxValue)
                },
                new Arrow[0]);
            Assert.AreEqual(Status.InvalidData, overflow.State);
            Assert.IsFalse(overflow.HasResult);
            Assert.AreEqual(0, overflow.ByArcher.Count);
            Assert.AreEqual(0, overflow.OutOfRangeArrowIds.Count);

            var extreme = ArcheryArrowSpine.Evaluate(
                Pallets,
                new[] { new Archer("L-max", 0L, long.MaxValue, 1L) },
                new[] { new Arrow("A-max", "L-max", long.MaxValue, true) });
            Assert.AreEqual(Status.Complete, extreme.State);
            CollectionAssert.AreEqual(new[] { "A-max" }, extreme.ByArcher[0].AssignedArrowIds);
        }

        [Test]
        public void RepeatsDeterministicallyWithoutMutatingInputs()
        {
            var archers = TypicalArchers();
            var arrows = TypicalArrows();
            var archersBefore = (Archer[])archers.Clone();
            var arrowsBefore = (Arrow[])arrows.Clone();

            var first = ArcheryArrowSpine.Evaluate(Pallets, archers, arrows);
            var second = ArcheryArrowSpine.Evaluate(Pallets, archers, arrows);

            Assert.AreEqual(first.State, second.State);
            Assert.AreEqual(first.TotalRequired, second.TotalRequired);
            Assert.AreEqual(first.TotalAssigned, second.TotalAssigned);
            Assert.AreEqual(first.TotalSpare, second.TotalSpare);
            Assert.AreEqual(first.TotalMissing, second.TotalMissing);
            Assert.AreEqual(first.TotalOutOfRange, second.TotalOutOfRange);
            Assert.AreEqual(first.TotalUnserviceableInRange, second.TotalUnserviceableInRange);
            CollectionAssert.AreEqual(first.OutOfRangeArrowIds, second.OutOfRangeArrowIds);
            for (int i = 0; i < first.ByArcher.Count; i++)
            {
                CollectionAssert.AreEqual(
                    first.ByArcher[i].AssignedArrowIds, second.ByArcher[i].AssignedArrowIds);
                CollectionAssert.AreEqual(
                    first.ByArcher[i].OutOfRangeArrowIds, second.ByArcher[i].OutOfRangeArrowIds);
            }
            CollectionAssert.AreEqual(archersBefore, archers);
            CollectionAssert.AreEqual(arrowsBefore, arrows);
            Assert.AreEqual("L-KN", archers[0].Id);
            Assert.AreEqual("A-su-spare", arrows[0].Id);
        }

        [Test]
        public void EmptyCatalogIsCompleteAndCaseSensitiveIdsStayDistinct()
        {
            var empty = ArcheryArrowSpine.Evaluate(Pallets, new Archer[0], new Arrow[0]);
            Assert.AreEqual(Status.Complete, empty.State);
            Assert.IsTrue(empty.HasResult);
            Assert.AreEqual(0L, empty.TotalRequired);
            Assert.AreEqual(0, empty.ByArcher.Count);
            Assert.AreEqual(0, empty.OutOfRangeArrowIds.Count);

            var caseSensitive = ArcheryArrowSpine.Evaluate(
                Pallets,
                new[]
                {
                    new Archer("l-su", 400L, 500L, 1L),
                    new Archer("L-SU", 400L, 500L, 1L)
                },
                new[]
                {
                    new Arrow("A-a", "L-SU", 450L, true),
                    new Arrow("A-B", "L-SU", 450L, true),
                    new Arrow("a-1", "l-su", 450L, true)
                });
            Assert.AreEqual(Status.Complete, caseSensitive.State);
            Assert.AreEqual("L-SU", caseSensitive.ByArcher[0].ArcherId);
            Assert.AreEqual("l-su", caseSensitive.ByArcher[1].ArcherId);
            CollectionAssert.AreEqual(new[] { "A-B" }, caseSensitive.ByArcher[0].AssignedArrowIds);
            CollectionAssert.AreEqual(new[] { "A-a" }, caseSensitive.ByArcher[0].SpareArrowIds);
            CollectionAssert.AreEqual(new[] { "a-1" }, caseSensitive.ByArcher[1].AssignedArrowIds);
        }
    }
}
