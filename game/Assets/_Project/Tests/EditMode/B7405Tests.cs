using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BookRelaySealTrail;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic crate IDs and seal numbers.
    public class B7405Tests
    {
        private static Crate[] Load() => new[] { new Crate("a", "01"), new Crate("Z", "02") };

        [Test]
        public void InterleavedAndRepeatable()
        {
            var crates = Load();
            var events = new[] { new Change("a", "01", "03"), new Change("Z", "02", "04"),
                new Change("a", "03", "1") };
            for (int run = 0; run < 2; run++)
            {
                var result = Replay(Feature.Pallets | Feature.LooseBulk, crates, events);
                Assert.AreEqual(Verdict.Compatible, result.Verdict);
                Assert.AreEqual(Outcome.Complete, result.Operation.Status);
                Assert.IsNull(result.Operation.ErrorIndex);
                Assert.AreEqual(new[] { "Z", "a" }, result.Operation.Trails.Keys);
                Assert.AreEqual(new[] { "01", "03", "1" }, result.Operation.Trails["a"]);
                Assert.AreEqual(new[] { "02", "04" }, result.Operation.Trails["Z"]);
                Assert.AreEqual("a", crates[0].Id);
                Assert.AreEqual("01", events[0].OldSeal);
            }
        }

        [Test]
        public void NoChanges()
        {
            var result = Replay(Feature.Pallets, Load(), new Change[0]).Operation;
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(new[] { "01" }, result.Trails["a"]);
        }

        [TestCase("a", "05", "01")]
        [TestCase("a", "05", "05")]
        [TestCase("a", "05", "02")]
        [TestCase("Z", "02", "03")]
        [TestCase("Z", "02", "05")]
        public void NeverRecycle(string id, string oldSeal, string next)
        {
            var result = Replay(Feature.Pallets, Load(), new[] {
                new Change("a", "01", "03"), new Change("a", "03", "05"),
                new Change(id, oldSeal, next), new Change("Z", "bad", "06")
            }).Operation;
            Assert.AreEqual(Outcome.SealReused, result.Status);
            Assert.AreEqual(2, result.ErrorIndex);
            Assert.AreEqual(new[] { "01", "03", "05" }, result.Trails["a"]);
            Assert.AreEqual(new[] { "02" }, result.Trails["Z"]);
        }

        [Test]
        public void FirstMismatchWinsEvenWhenNewNumberUsed()
        {
            var result = Replay(Feature.Pallets, Load(), new[] {
                new Change("a", "01", "03"), new Change("a", "01", "02"), default
            }).Operation;
            Assert.AreEqual(Outcome.OldSealMismatch, result.Status);
            Assert.AreEqual(1, result.ErrorIndex);
            Assert.AreEqual(new[] { "01", "03" }, result.Trails["a"]);
        }

        [TestCase(null, "01", "03")]
        [TestCase("A", "01", "03")]
        [TestCase("a", " ", "03")]
        [TestCase("a", "01", "")]
        [TestCase("a", "01", "01 ")]
        public void InvalidChange(string id, string oldSeal, string next)
        {
            var result = Replay(Feature.Pallets, Load(), new[] { new Change(id, oldSeal, next) }).Operation;
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.ErrorIndex);
        }

        [TestCase("a", "02")]
        [TestCase("b", "01")]
        [TestCase("", "02")]
        [TestCase("b", null)]
        public void InvalidManifest(string id, string seal)
        {
            var crates = new[] { new Crate("a", "01"), new Crate(id, seal) };
            var result = Replay(Feature.Pallets, crates, new Change[0]).Operation;
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.ErrorIndex);
            Assert.AreEqual(0, result.Trails.Count);
        }

        [Test]
        public void MissingInputs()
        {
            Assert.AreEqual(Outcome.InvalidData, Replay(Feature.Pallets, null, new Change[0]).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Feature.Pallets, new Crate[0], new Change[0]).Operation.Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Feature.Pallets, Load(), null).Operation.Status);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)8, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void CargoGate(Feature? declared, Verdict expected)
        {
            var result = Replay(declared, null, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Operation);
        }
    }
}
