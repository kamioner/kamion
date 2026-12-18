using System;
using Game.Gameplay;
using NUnit.Framework;
using Lens = Game.Gameplay.CinemaCases.Lens;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic lens and case IDs.
    public class B6505Tests
    {
        private static Lens L(string id, params string[] choices) => new Lens(id, choices);

        [Test]
        public void MovesFirstLensOnlyWhenNeeded()
        {
            var boxes = new[] { "y", "x" };
            var a = L("A", "y", "x");
            var first = CinemaCases.Assign(Feature.Pallets, new[] { a }, boxes);
            Assert.AreEqual(Verdict.Compatible, first.Status);
            Assert.AreEqual(("A", "x"), first.Assignment.Pairs[0]);
            var full = CinemaCases.Assign(Feature.Pallets, new[] { L("B", "x"), a }, boxes);
            CollectionAssert.AreEqual(new[] { ("A", "y"), ("B", "x") }, full.Assignment.Pairs);
            Assert.IsEmpty(full.Assignment.Missing);
        }

        [Test]
        public void ReassignsAlongLongerPath()
        {
            var result = CinemaCases.Assign(Feature.Pallets | Feature.LooseBulk,
                new[] { L("A", "x", "y"), L("B", "y", "z"), L("C", "x") },
                new[] { "x", "y", "z" }).Assignment;
            CollectionAssert.AreEqual(new[] { ("A", "y"), ("B", "z"), ("C", "x") }, result.Pairs);
        }

        [Test]
        public void StableOrdinalShortageDoesNotMutateInputs()
        {
            var boxes = new[] { "a", "Z" };
            var lenses = new[] { L("c"), L("b", boxes), L("a", boxes), L("Z", boxes) };
            for (int i = 0; i < 2; i++)
            {
                var result = CinemaCases.Assign(Feature.Pallets, lenses, boxes).Assignment;
                CollectionAssert.AreEqual(new[] { ("Z", "Z"), ("a", "a") }, result.Pairs);
                CollectionAssert.AreEqual(new[] { "b", "c" }, result.Missing);
                CollectionAssert.AreEqual(new[] { "a", "Z" }, boxes);
                Assert.AreEqual("c", lenses[0].Id);
            }
        }

        [Test]
        public void EmptyInventoryAndEmptyDemand()
        {
            var empty = Array.Empty<string>();
            Assert.IsEmpty(CinemaCases.Assign(Feature.Pallets, Array.Empty<Lens>(), empty).Assignment.Pairs);
            CollectionAssert.AreEqual(new[] { "A" },
                CinemaCases.Assign(Feature.Pallets, new[] { L("A") }, empty).Assignment.Missing);
        }

        [TestCase(-1, Verdict.Unknown)]
        [TestCase(8, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        [TestCase(2, Verdict.Incompatible)]
        public void GatePrecedesMatching(int flags, Verdict expected)
        {
            Feature? declared = flags == -1 ? (Feature?)null : (Feature)flags;
            var result = CinemaCases.Assign(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Assignment);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var boxes = new[] { "x" };
            var valid = new[] { L("A", "x") };
            void Invalid(Lens[] lenses, string[] ids) =>
                Assert.Catch<ArgumentException>(() => CinemaCases.Assign(Feature.Pallets, lenses, ids));
            Invalid(null, boxes);
            Invalid(valid, null);
            Invalid(new[] { new Lens("A", null) }, boxes);
            Invalid(new[] { L(null) }, boxes);
            Invalid(new[] { L(" ") }, boxes);
            Invalid(valid, new[] { "x", " x" });
            Invalid(new[] { L("A"), L("A") }, boxes);
            Invalid(valid, new[] { "x", "x" });
            Invalid(new[] { L("A", "x", "x") }, boxes);
            Invalid(new[] { L("A", "y") }, boxes);
        }
    }
}
