using System;
using NUnit.Framework;
using Game.Gameplay;
using Crate = Game.Gameplay.PipeLabelSwap.Crate;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public sealed class B5413Tests
    {
        // WORKING_VALUE: synthetic workshop manifest.
        [Test]
        public void ThreeCycleSkipsCorrectCrateAndPreservesInput()
        {
            var crates = new[] {
                new Crate("C", "x", "z"), new Crate("B", "z", "y"),
                new Crate("0", "ok", "ok"), new Crate("A", "y", "x")
            };
            var before = (Crate[])crates.Clone();
            var run = PipeLabelSwap.Analyze(Feature.Pallets | Feature.Refrigeration, crates);
            Assert.AreEqual(Verdict.Compatible, run.Status);
            Assert.AreEqual(2, run.Result.MinimumSwaps);
            Assert.AreEqual(1, run.Result.Cycles.Count);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, run.Result.Cycles[0]);
            CollectionAssert.AreEqual(before, crates);
        }

        [Test]
        public void DisjointCyclesAreOrdinalRegardlessOfInputOrder()
        {
            var crates = new[] {
                new Crate("a", "b", "a"), new Crate("Z", "Y", "Z"),
                new Crate("b", "a", "b"), new Crate("Y", "Z", "Y")
            };
            for (int i = 0; i < 2; i++)
            {
                var plan = PipeLabelSwap.Analyze(Feature.Pallets, crates).Result;
                Assert.AreEqual(2, plan.MinimumSwaps);
                Assert.AreEqual(2, plan.Cycles.Count);
                CollectionAssert.AreEqual(new[] { "Y", "Z" }, plan.Cycles[0]);
                CollectionAssert.AreEqual(new[] { "a", "b" }, plan.Cycles[1]);
                Array.Reverse(crates);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void IdentityNeedsNoSwaps(bool empty)
        {
            var crates = empty ? Array.Empty<Crate>() : new[] { new Crate("A", "x", "x") };
            var plan = PipeLabelSwap.Analyze(Feature.Pallets, crates).Result;
            Assert.AreEqual(0, plan.MinimumSwaps);
            Assert.IsEmpty(plan.Cycles);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.LooseBulk, Verdict.Incompatible)]
        public void GatePrecedesManifestValidation(Feature? declared, Verdict expected)
        {
            var run = PipeLabelSwap.Analyze(declared, null);
            Assert.AreEqual(expected, run.Status);
            Assert.IsNull(run.Result);
        }

        [Test]
        public void NullManifestIsInvalid()
        {
            Assert.Throws<ArgumentNullException>(() => PipeLabelSwap.Analyze(Feature.Pallets, null));
        }

        [TestCase("B", "x", "y")]
        [TestCase("B", "y", "x")]
        [TestCase("A", "y", "y")]
        [TestCase("B", "z", "y")]
        [TestCase(null, "y", "y")]
        [TestCase("B", " ", "y")]
        [TestCase("B", "y", "")]
        public void RejectsInvalidBijection(string id, string current, string target)
        {
            var crates = new[] { new Crate("A", "x", "x"), new Crate(id, current, target) };
            Assert.Throws<ArgumentException>(() => PipeLabelSwap.Analyze(Feature.Pallets, crates));
        }
    }
}
