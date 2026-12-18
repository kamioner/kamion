using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public class B4810Tests
    {
        // WORKING_VALUE: synthetic rows, requests and capacities in pallet slots.
        const Feature P = Feature.Pallets;

        [Test]
        public void RestoresBlockersAndFindsLaterPeakWithoutMutatingInputs()
        {
            var row = new[] { "Z", "a", "A", "B", "C" };
            var order = new[] { "a", "C", "A" };
            var check = CandleStack.Check(P | Feature.Refrigeration, row, order, 0);
            Assert.AreEqual(Verdict.Compatible, check.Status);
            var plan = check.Result;
            Assert.IsFalse(plan.Fits);
            Assert.AreEqual(3, plan.Peak);
            Assert.AreSame(plan.Issues[0], plan.FirstOverCapacity);
            Assert.AreEqual(3, plan.Issues.Count);
            Assert.AreEqual("a", plan.Issues[0].PalletId);
            Assert.AreEqual("C", plan.Issues[1].PalletId);
            Assert.AreEqual("A", plan.Issues[2].PalletId);
            CollectionAssert.AreEqual(new[] { "Z" }, plan.Issues[0].Blockers);
            CollectionAssert.AreEqual(new[] { "Z", "A", "B" }, plan.Issues[1].Blockers);
            CollectionAssert.AreEqual(new[] { "Z" }, plan.Issues[2].Blockers);
            CollectionAssert.AreEqual(new[] { "Z", "a", "A", "B", "C" }, row);
            CollectionAssert.AreEqual(new[] { "a", "C", "A" }, order);
        }

        [Test]
        public void EqualityFitsAndFirstExcessCanBeLater()
        {
            var row = new[] { "B", "A", "C", "D" };
            var order = new[] { "A", "D", "C", "B" };
            var small = CandleStack.Check(P, row, order, 1).Result;
            Assert.AreEqual("D", small.FirstOverCapacity.PalletId);
            CollectionAssert.AreEqual(new[] { "B", "C" }, small.Issues[1].Blockers);
            var exact = CandleStack.Check(P, row, order, 2).Result;
            Assert.IsTrue(exact.Fits);
            Assert.IsNull(exact.FirstOverCapacity);
            Assert.AreEqual(2, exact.Peak);
            Assert.IsEmpty(exact.Issues[3].Blockers);
        }

        [Test]
        public void EmptyAndDoorFirstNeedNoSpace()
        {
            var empty = Array.Empty<string>();
            Assert.IsEmpty(CandleStack.Check(P, empty, empty, 0).Result.Issues);
            var row = new[] { "A", "B" };
            var plan = CandleStack.Check(P, row, row, 0).Result;
            Assert.IsTrue(plan.Fits);
            Assert.AreEqual(0, plan.Peak);
            Assert.IsTrue(CandleStack.Check(P, row, new[] { "B" }, int.MaxValue).Result.Fits);
        }

        [Test]
        public void CargoFitGatesCalculation()
        {
            var row = new[] { "A" };
            var unknown = CandleStack.Check(null, row, row, 0);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalidFlags = CandleStack.Check((Feature)8, row, row, 0);
            Assert.AreEqual(Verdict.Unknown, invalidFlags.Status);
            Assert.IsNull(invalidFlags.Result);
            var incompatible = CandleStack.Check(Feature.None, row, row, 0);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void RejectsInvalidCourses()
        {
            var row = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => CandleStack.Check(P, null, row, 0));
            Assert.Throws<ArgumentNullException>(() => CandleStack.Check(P, row, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CandleStack.Check(P, row, row, -1));
            Assert.Throws<ArgumentException>(() => CandleStack.Check(P, new[] { "A", "A" }, row, 0));
            Assert.Throws<ArgumentException>(() => CandleStack.Check(P, new[] { " " }, row, 0));
            Assert.Throws<ArgumentException>(() => CandleStack.Check(P, row, new[] { "" }, 0));
            Assert.Throws<ArgumentException>(() => CandleStack.Check(P, row, new[] { "a" }, 0));
            Assert.Throws<ArgumentException>(() => CandleStack.Check(P, row, new[] { "A", "A" }, 0));
        }
    }
}
