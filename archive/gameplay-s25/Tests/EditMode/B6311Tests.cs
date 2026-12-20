using System;
using Game.Gameplay;
using NUnit.Framework;
using R = Game.Gameplay.FoldCrateRejects.Reason;
using static Game.Gameplay.FoldCrateRejects;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate IDs and inspection readings.
    public class B6311Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly string[] Empty = Array.Empty<string>();

        [Test]
        public void CombinesReasonsAndPreservesInputs()
        {
            var delivery = new[] { "a", "Z", "2", "10" };
            var bottom = new[] { "a", "Z", "a" };
            var walls = new[] { "a" };
            var locks = new[] { "a", "a" };
            var run = Check(Pallets | CargoFit.Feature.Refrigeration, delivery, bottom, walls, locks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.AreEqual(2, run.Result.RejectedCount);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, run.Result.Rejected.Keys);
            Assert.AreEqual(R.Bottom, run.Result.Rejected["Z"]);
            Assert.AreEqual(R.Bottom | R.Walls | R.Locks, run.Result.Rejected["a"]);
            CollectionAssert.AreEqual(new[] { "10", "2" }, run.Result.Accepted);
            CollectionAssert.AreEqual(new[] { "a", "Z", "2", "10" }, delivery);
            CollectionAssert.AreEqual(new[] { "a", "Z", "a" }, bottom);
            CollectionAssert.AreEqual(new[] { "a" }, walls);
            CollectionAssert.AreEqual(new[] { "a", "a" }, locks);
        }

        [Test]
        public void ReorderingAndRepeatingDoesNotChangeReport()
        {
            var ids = new[] { "a", "A", "B" };
            var first = Check(Pallets, ids, Empty, new[] { "a", "B" }, new[] { "A" }).Result;
            var second = Check(Pallets, new[] { "B", "A", "a" }, Empty,
                new[] { "B", "a", "B" }, new[] { "A" }).Result;
            Assert.AreEqual(3, first.RejectedCount);
            Assert.AreEqual(0, first.Accepted.Count);
            Assert.AreEqual(R.Walls, first.Rejected["a"]);
            Assert.AreEqual(R.Locks, first.Rejected["A"]);
            CollectionAssert.AreEqual(first.Rejected, second.Rejected);
            CollectionAssert.AreEqual(first.Accepted, second.Accepted);
        }

        [Test]
        public void NoDefectsOrEmptyDelivery()
        {
            var clean = Check(Pallets, new[] { "B", "A" }, Empty, Empty, Empty).Result;
            Assert.AreEqual(0, clean.RejectedCount);
            CollectionAssert.AreEqual(new[] { "A", "B" }, clean.Accepted);
            var empty = Check(Pallets, Empty, Empty, Empty, Empty).Result;
            Assert.AreEqual(0, empty.RejectedCount);
            Assert.AreEqual(0, empty.Accepted.Count);
        }

        [Test]
        public void InvalidManifestOrReading()
        {
            var ids = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, null, Empty, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, ids, null, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, ids, Empty, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Check(Pallets, ids, Empty, Empty, null));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { "A", "A" }, Empty, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { " " }, Empty, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, new[] { "A " }, Empty, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, new[] { "a" }, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, ids, new string[] { null }, Empty));
            Assert.Throws<ArgumentException>(() => Check(Pallets, ids, ids, ids, new[] { "B" }));
        }

        [Test]
        public void BlockedCoursesHaveNoReport()
        {
            var unknown = Check(null, null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalid = Check((CargoFit.Feature)int.MaxValue, Empty, Empty, Empty, Empty);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var blocked = Check(CargoFit.Feature.None, Empty, Empty, Empty, Empty);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }
    }
}
