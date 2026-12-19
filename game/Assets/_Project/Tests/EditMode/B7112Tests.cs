using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileCracks;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tile IDs and declarations.
    public class B7112Tests
    {
        private static readonly string[] Empty = Array.Empty<string>();
        private static readonly string[] One = { "A" };

        [Test]
        public void SeparatesChangesInOrdinalOrderWithoutMutatingInputs()
        {
            var manifest = new[] { "z", "a", "Z", "A", "B", "b", "unused" };
            var sent = new[] { "b", "a", "B", "A" };
            var received = new[] { "z", "b", "Z", "B" };
            for (int i = 0; i < 2; i++)
            {
                var comparison = Compare(Feature.Pallets | Feature.LooseBulk, manifest, sent, received);
                Assert.AreEqual(Verdict.Compatible, comparison.Verdict);
                Assert.AreEqual(new[] { "Z", "z" }, comparison.Result.NewCracks);
                Assert.AreEqual(new[] { "B", "b" }, comparison.Result.ExistingCracks);
                Assert.AreEqual(new[] { "A", "a" }, comparison.Result.MissingReports);
            }
            Assert.AreEqual(new[] { "z", "a", "Z", "A", "B", "b", "unused" }, manifest);
            Assert.AreEqual(new[] { "b", "a", "B", "A" }, sent);
            Assert.AreEqual(new[] { "z", "b", "Z", "B" }, received);
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void SingleTile(bool sent, bool received)
        {
            var report = Compare(Feature.Pallets, One, sent ? One : Empty, received ? One : Empty).Result;
            Assert.AreEqual(!sent && received ? One : Empty, report.NewCracks);
            Assert.AreEqual(sent && received ? One : Empty, report.ExistingCracks);
            Assert.AreEqual(sent && !received ? One : Empty, report.MissingReports);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            CheckGate(null, Verdict.Unknown);
            CheckGate((Feature)int.MaxValue, Verdict.Unknown);
            CheckGate(Feature.None, Verdict.Incompatible);
            CheckGate(Feature.Refrigeration, Verdict.Incompatible);
        }

        private static void CheckGate(Feature? declared, Verdict expected)
        {
            var comparison = Compare(declared, null, null, null);
            Assert.AreEqual(expected, comparison.Verdict);
            Assert.IsNull(comparison.Result);
        }

        [Test]
        public void RejectsMissingInputsAndEmptyManifest()
        {
            Assert.Throws<ArgumentNullException>(() => Compare(Feature.Pallets, null, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Feature.Pallets, One, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Compare(Feature.Pallets, One, Empty, null));
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, Empty, Empty, Empty));
        }

        [Test]
        public void RejectsDuplicatesAndUnknownTilesAtEitherStage()
        {
            var twice = new[] { "A", "A" };
            var unknown = new[] { "a" };
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, twice, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, One, twice, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, One, Empty, twice));
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, One, unknown, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, One, Empty, unknown));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(" A")]
        [TestCase("A ")]
        public void RejectsMalformedIds(string id)
        {
            var bad = new[] { id };
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, bad, Empty, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, One, bad, Empty));
            Assert.Throws<ArgumentException>(() => Compare(Feature.Pallets, One, Empty, bad));
        }
    }
}
