using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ShuttleStringReel;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional repair orders, lengths in mm.
    public class B9606Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentShortestThenOrdinalAndPreservesInputs()
        {
            var stock = new[] { ("a", "X", 15000L), ("B", "X", 15000L), ("C", "Y", 9000L), ("D", "X", 21000L) };
            var jobs = new[] { ("z", "X", 9000L), ("r", "X", 6000L), ("b", "X", 16000L), ("a", "X", 5000L) };
            var beforeStock = (Array)stock.Clone();
            var beforeJobs = (Array)jobs.Clone();
            var (status, plan) = Cut(Pallets, stock, jobs);
            Assert.AreEqual(CargoFit.Verdict.Compatible, status);
            CollectionAssert.AreEqual(new[] { ("z", "B"), ("r", "B"), ("b", "D"), ("a", "D") }, plan.Cuts);
            CollectionAssert.AreEqual(new[] { ("B", "X", 0L), ("C", "Y", 9000L), ("D", "X", 0L), ("a", "X", 15000L) }, plan.Remaining);
            Assert.AreEqual(0, plan.Skipped.Count);
            var repeat = Cut(Pallets, stock, jobs).Plan;
            CollectionAssert.AreEqual(plan.Cuts, repeat.Cuts);
            CollectionAssert.AreEqual(plan.Remaining, repeat.Remaining);
            CollectionAssert.AreEqual(beforeStock, stock);
            CollectionAssert.AreEqual(beforeJobs, jobs);
        }

        [Test]
        public void NeverSplicesOrConsumesOnFailure()
        {
            var plan = Cut(Pallets, new[] { ("A", "X", 4000L), ("B", "X", 6000L) },
                new[] { ("z", "X", 10000L), ("a", "x", 4000L), ("b", "X", 6000L) }).Plan;
            CollectionAssert.AreEqual(new[] { "z", "a" }, plan.Skipped);
            CollectionAssert.AreEqual(new[] { ("b", "B") }, plan.Cuts);
            CollectionAssert.AreEqual(new[] { ("A", "X", 4000L), ("B", "X", 0L) }, plan.Remaining);
        }

        [Test]
        public void DoesNotSumLengths()
        {
            var plan = Cut(Pallets, new[] { ("A", "X", long.MaxValue), ("B", "X", 1L) },
                new[] { ("z", "X", long.MaxValue) }).Plan;
            CollectionAssert.AreEqual(new[] { ("A", "X", 0L), ("B", "X", 1L) }, plan.Remaining);
        }

        [Test]
        public void GatesBeforeValidation()
        {
            var unknown = Cut(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var blocked = Cut(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Plan);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var valid = new[] { ("A", "X", 1L) };
            var duplicate = new[] { ("A", "X", 1L), ("A", "Y", 2L) };
            Assert.Throws<ArgumentNullException>(() => Cut(Pallets, null, valid));
            Assert.Throws<ArgumentNullException>(() => Cut(Pallets, valid, null));
            Assert.Throws<ArgumentException>(() => Cut(Pallets, duplicate, valid));
            Assert.Throws<ArgumentException>(() => Cut(Pallets, valid, duplicate));
            Assert.Throws<ArgumentException>(() => Cut(Pallets, new[] { (" ", "X", 1L) }, valid));
            Assert.Throws<ArgumentException>(() => Cut(Pallets, valid, new[] { ("r", "", 1L) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cut(Pallets, new[] { ("A", "X", -1L) }, valid));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cut(Pallets, valid, new[] { ("r", "X", 0L) }));
        }
    }
}
