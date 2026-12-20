using System;
using Game.Gameplay;
using NUnit.Framework;
using R = Game.Gameplay.KayakRepair;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // Scenario examples are WORKING_VALUE.
    public class B4714Tests
    {
        static R.Report Open(string hull, string code, long minute = 0)
            => new R.Report(minute, hull, code, R.Action.Open);

        static R.Report Close(string hull, string code, long minute = 0)
            => new R.Report(minute, hull, code, R.Action.Close);

        [Test]
        public void RepeatedSignalAndPartialRepairStayLocalToHull()
        {
            var hulls = new[] { "b", "a", "B", "A" };
            var log = new[] {
                Open("b", "Z"), Open("b", "Z"), Open("b", "a"), Open("B", "Z"),
                Open("B", "a"), Open("A", "Z"), Open("A", "Z")
            };
            var before = R.Evaluate(F.Pallets | F.Refrigeration, hulls, log);
            Assert.AreEqual(V.Compatible, before.Status);
            CollectionAssert.AreEqual(new[] { "a" }, before.Plan.Ready);
            Assert.AreEqual(3, before.Plan.Waiting.Count);
            CollectionAssert.AreEqual(new[] { "Z" }, before.Plan.Waiting[0].ActiveCodes);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, before.Plan.Waiting[2].ActiveCodes);

            var history = new System.Collections.Generic.List<R.Report>(log) {
                Close("b", "Z", 1439), Close("A", "Z", 1440)
            };
            var snapshot = history.ToArray();
            var after = R.Evaluate(F.Pallets, hulls, history).Plan;
            CollectionAssert.AreEqual(new[] { "A", "a" }, after.Ready);
            Assert.AreEqual(2, after.Waiting.Count);
            Assert.AreEqual("B", after.Waiting[0].HullId);
            CollectionAssert.AreEqual(new[] { "Z", "a" }, after.Waiting[0].ActiveCodes);
            Assert.AreEqual("b", after.Waiting[1].HullId);
            CollectionAssert.AreEqual(new[] { "a" }, after.Waiting[1].ActiveCodes);
            CollectionAssert.AreEqual(snapshot, history);
            CollectionAssert.AreEqual(new[] { "b", "a", "B", "A" }, hulls);
        }

        [Test]
        public void SameMinuteOrderAndReopeningAtLastMinute()
        {
            var plan = R.Evaluate(F.Pallets, new[] { "A", "B" }, new[] {
                Close("A", "X"), Open("A", "X"), Close("A", "X"),
                Open("A", "X", long.MaxValue), Open("B", "X", long.MaxValue),
                Close("B", "X", long.MaxValue)
            }).Plan;
            CollectionAssert.AreEqual(new[] { "B" }, plan.Ready);
            Assert.AreEqual(1, plan.Waiting.Count);
            Assert.AreEqual("A", plan.Waiting[0].HullId);
            CollectionAssert.AreEqual(new[] { "X" }, plan.Waiting[0].ActiveCodes);
        }

        [Test]
        public void EmptyBatchIsAValidPlan()
        {
            var plan = R.Evaluate(F.Pallets, Array.Empty<string>(), Array.Empty<R.Report>()).Plan;
            Assert.IsEmpty(plan.Ready);
            Assert.IsEmpty(plan.Waiting);
        }

        [TestCase(null, V.Unknown)]
        [TestCase((F)9, V.Unknown)]
        [TestCase(F.None, V.Incompatible)]
        [TestCase(F.LooseBulk, V.Incompatible)]
        public void GatePrecedesValidation(F? declared, V expected)
        {
            var result = R.Evaluate(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void RejectsInvalidBatch()
        {
            var empty = Array.Empty<R.Report>();
            Assert.Throws<ArgumentNullException>(() => R.Evaluate(F.Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => R.Evaluate(F.Pallets, new[] { "A" }, null));
            Assert.Throws<ArgumentException>(() => R.Evaluate(F.Pallets, new[] { " " }, empty));
            Assert.Throws<ArgumentException>(() => R.Evaluate(F.Pallets, new[] { "A", "A" }, empty));
        }

        [TestCase("", "X")]
        [TestCase("B", "X")]
        [TestCase("A", " ")]
        [TestCase("A", null)]
        public void RejectsInvalidReference(string hull, string code)
        {
            Assert.Throws<ArgumentException>(() =>
                R.Evaluate(F.Pallets, new[] { "A" }, new[] { Open(hull, code) }));
        }

        [Test]
        public void RejectsInvalidTimeOrAction()
        {
            var ids = new[] { "A" };
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                R.Evaluate(F.Pallets, ids, new[] { Open("A", "X", -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                R.Evaluate(F.Pallets, ids, new[] { Open("A", "X", long.MaxValue), Close("A", "X") }));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                R.Evaluate(F.Pallets, ids, new[] { new R.Report(0, "A", "X", (R.Action)2) }));
        }
    }
}
