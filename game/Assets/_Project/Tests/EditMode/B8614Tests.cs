using System;
using Game.Gameplay;
using NUnit.Framework;
using Copy = Game.Gameplay.LibraryRunRepair.Copy;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.LibraryRunRepair.Outcome;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional copy IDs, masses in grams, continuous simulation minutes.
    public sealed class B8614Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void TypicalShipmentPrefersReservedThenLongestWait()
        {
            var copies = TypicalCopies();
            var result = LibraryRunRepair.Select(Pallets, 600, 540, 720, 30, 2500, copies);

            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            Assert.IsNotNull(result.Plan);
            CollectionAssert.AreEqual(new[] { "ciezki-A", "lekki-B", "zwykly-D" }, result.Plan.ShippedIds);
            CollectionAssert.AreEqual(new[] { "zwykly-C", "zwykly-E" }, result.Plan.SkippedIds);
            Assert.AreEqual(2500L, result.Plan.ShippedMassG);
            Assert.AreEqual(0L, result.Plan.RemainingMassG);
            Assert.AreEqual(600L, result.Plan.ServiceStartMinute);
            Assert.AreEqual(630L, result.Plan.ServiceEndMinute);
        }

        [Test]
        public void HeavyFirstVolumeDoesNotBlockLighter()
        {
            var copies = new[]
            {
                new Copy("tom-zwykly", 500, false, 5),
                new Copy("tom-ciezki", 1200, true, 10),
                new Copy("tom-lekki", 400, true, 20)
            };
            var result = LibraryRunRepair.Select(Pallets, 100, 80, 140, 20, 1000, copies);

            Assert.AreEqual(Outcome.Success, result.Status);
            CollectionAssert.AreEqual(new[] { "tom-lekki", "tom-zwykly" }, result.Plan.ShippedIds);
            CollectionAssert.AreEqual(new[] { "tom-ciezki" }, result.Plan.SkippedIds);
            Assert.AreEqual(900L, result.Plan.ShippedMassG);
            Assert.AreEqual(100L, result.Plan.RemainingMassG);
        }

        [Test]
        public void ServiceEndingAtWindowCloseIsAllowed()
        {
            var copies = new[] { new Copy("tom-1", 200, true, 10) };
            var allowed = LibraryRunRepair.Select(Pallets, 690, 600, 720, 30, 500, copies);
            Assert.AreEqual(Outcome.Success, allowed.Status);
            Assert.AreEqual(690L, allowed.Plan.ServiceStartMinute);
            Assert.AreEqual(720L, allowed.Plan.ServiceEndMinute);

            var late = LibraryRunRepair.Select(Pallets, 691, 600, 720, 30, 500, copies);
            Assert.AreEqual(Verdict.Compatible, late.Fit);
            Assert.AreEqual(Outcome.Infeasible, late.Status);
            Assert.IsNull(late.Plan);

            var closed = LibraryRunRepair.Select(Pallets, 720, 600, 720, 10, 500, copies);
            Assert.AreEqual(Outcome.Infeasible, closed.Status);
            Assert.IsNull(closed.Plan);
        }

        [Test]
        public void EqualWaitUsesOrdinalId()
        {
            var copies = new[]
            {
                new Copy("b", 100, true, 40),
                new Copy("B", 100, true, 40),
                new Copy("a", 100, false, 10)
            };
            var result = LibraryRunRepair.Select(Pallets, 50, 0, 80, 5, 250, copies);
            CollectionAssert.AreEqual(new[] { "B", "b" }, result.Plan.ShippedIds);
            CollectionAssert.AreEqual(new[] { "a" }, result.Plan.SkippedIds);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = LibraryRunRepair.Select(null, -1, -1, -1, -1, -1, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Blocked, unknown.Status);
            Assert.IsNull(unknown.Plan);

            var unknownFlag = LibraryRunRepair.Select((Feature)8, -1, -1, -1, -1, -1, null);
            Assert.AreEqual(Verdict.Unknown, unknownFlag.Fit);
            Assert.AreEqual(Outcome.Blocked, unknownFlag.Status);
            Assert.IsNull(unknownFlag.Plan);

            var blocked = LibraryRunRepair.Select(Feature.None, -1, -1, -1, -1, -1, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(Outcome.Blocked, blocked.Status);
            Assert.IsNull(blocked.Plan);

            var extra = LibraryRunRepair.Select(Feature.Pallets | Feature.Refrigeration,
                600, 540, 720, 30, 2500, TypicalCopies());
            Assert.AreEqual(Verdict.Compatible, extra.Fit);
            Assert.AreEqual(Outcome.Success, extra.Status);
        }

        [Test]
        public void InvalidInput()
        {
            var one = new[] { new Copy("A", 100, true, 1) };
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200, null));
            AssertInvalid(LibraryRunRepair.Select(Pallets, -1, 0, 20, 5, 200, one));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, -1, 20, 5, 200, one));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 0, 5, 200, one));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, -1, 200, one));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, -1, one));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200,
                new[] { new Copy(" ", 100, true, 1) }));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200,
                new[] { new Copy(" A", 100, true, 1) }));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200,
                new[] { new Copy("A\n", 100, true, 1) }));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200,
                new[] { new Copy("A", 100, true, 1), new Copy("A", 50, false, 2) }));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200,
                new[] { new Copy("A", 0, true, 1) }));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200,
                new[] { new Copy("A", 100, true, -1) }));
            AssertInvalid(LibraryRunRepair.Select(Pallets, 10, 0, 20, 5, 200,
                new[] { new Copy("A", 100, true, 11) }));
        }

        [Test]
        public void RepeatableWithoutMutation()
        {
            var copies = TypicalCopies();
            var before = (Copy[])copies.Clone();
            var first = LibraryRunRepair.Select(Pallets, 600, 540, 720, 30, 2500, copies);
            var again = LibraryRunRepair.Select(Pallets, 600, 540, 720, 30, 2500, copies);
            var reversed = LibraryRunRepair.Select(Pallets, 600, 540, 720, 30, 2500,
                new[] { copies[4], copies[3], copies[2], copies[1], copies[0] });

            CollectionAssert.AreEqual(before, copies);
            CollectionAssert.AreEqual(first.Plan.ShippedIds, again.Plan.ShippedIds);
            CollectionAssert.AreEqual(first.Plan.SkippedIds, again.Plan.SkippedIds);
            Assert.AreEqual(first.Plan.ShippedMassG, again.Plan.ShippedMassG);
            CollectionAssert.AreEqual(first.Plan.ShippedIds, reversed.Plan.ShippedIds);
            CollectionAssert.AreEqual(first.Plan.SkippedIds, reversed.Plan.SkippedIds);
        }

        private static Copy[] TypicalCopies() => new[]
        {
            new Copy("zwykly-C", 500, false, 50),
            new Copy("lekki-B", 400, true, 200),
            new Copy("zwykly-E", 900, false, 80),
            new Copy("ciezki-A", 1800, true, 100),
            new Copy("zwykly-D", 300, false, 80)
        };

        private static void AssertInvalid(
            (Verdict Fit, Outcome Status, LibraryRunRepair.Result Plan) result)
        {
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Plan);
        }
    }
}
