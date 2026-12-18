using System;
using Game.Gameplay;
using NUnit.Framework;
using Sets = Game.Gameplay.PipeReturnSets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic workshop identifiers and declarations.
    public class B5412Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly string[] Empty = Array.Empty<string>();

        [Test]
        public void MixedCourseReportsEveryReasonOnce()
        {
            var voices = new[]
            {
                new Sets.Voice("b", new[] { "x" }),
                new Sets.Voice("Z", new[] { "y", "w", "a", "B", "A" }),
                new Sets.Voice("F", new[] { "2", "1" }),
                new Sets.Voice("D", new[] { "3" })
            };
            var outcome = Sets.Evaluate(Pallets | CargoFit.Feature.LooseBulk, voices,
                new[] { "1", "3", "2", "y", "y", "extra" }, new[] { "y", "A", "A" });
            Assert.AreEqual(CargoFit.Verdict.Compatible, outcome.Status);
            var report = outcome.Result;
            CollectionAssert.AreEqual(new[] { "D", "F" }, report.Ready);
            Assert.AreEqual(2, report.Blocked.Count);
            var first = report.Blocked[0];
            Assert.AreEqual("Z", first.Id);
            CollectionAssert.AreEqual(new[] { "A", "y" }, first.Held);
            CollectionAssert.AreEqual(new[] { "B", "a", "w" }, first.Missing);
            Assert.AreEqual("b", report.Blocked[1].Id);
            CollectionAssert.AreEqual(new[] { "x" }, report.Blocked[1].Missing);
            Assert.IsEmpty(report.Blocked[1].Held);
        }

        [Test]
        public void LastPartMovesVoiceFromMissingToReadyToHeld()
        {
            var voices = new[] { new Sets.Voice("F", new[] { "p" }) };
            var before = Sets.Evaluate(Pallets, voices, Empty, Empty).Result;
            Assert.IsEmpty(before.Ready);
            CollectionAssert.AreEqual(new[] { "p" }, before.Blocked[0].Missing);
            var parts = new[] { "p" };
            var ready = Sets.Evaluate(Pallets, voices, parts, Empty).Result;
            CollectionAssert.AreEqual(new[] { "F" }, ready.Ready);
            Assert.IsEmpty(ready.Blocked);
            var blocked = Sets.Evaluate(Pallets, voices, parts, parts).Result;
            Assert.IsEmpty(blocked.Ready);
            CollectionAssert.AreEqual(parts, blocked.Blocked[0].Held);
            Assert.IsEmpty(blocked.Blocked[0].Missing);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Sets.Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var flags = Sets.Evaluate((CargoFit.Feature)9, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Result);
            var rejected = Sets.Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Result);
        }

        [Test]
        public void InvalidDefinitionsAreRejected()
        {
            var voice = new Sets.Voice("F", new[] { "p" });
            void Reject(params Sets.Voice[] voices) =>
                Assert.Throws<ArgumentException>(() => Sets.Evaluate(Pallets, voices, Empty, Empty));
            Reject(new Sets.Voice("F", Empty));
            Reject(new Sets.Voice("F", null));
            Reject(new Sets.Voice(" ", new[] { "p" }));
            Reject(new Sets.Voice("F", new[] { "p", "p" }));
            Reject(new Sets.Voice("F", new string[] { null }));
            Reject(voice, new Sets.Voice("F", new[] { "q" }));
            Reject((Sets.Voice)null);
        }

        [Test]
        public void InvalidListsAndIdsAreRejected()
        {
            var voices = new[] { new Sets.Voice("F", new[] { "p" }) };
            Assert.Throws<ArgumentNullException>(() => Sets.Evaluate(Pallets, null, Empty, Empty));
            Assert.Throws<ArgumentNullException>(() => Sets.Evaluate(Pallets, voices, null, Empty));
            Assert.Throws<ArgumentNullException>(() => Sets.Evaluate(Pallets, voices, Empty, null));
            Assert.Throws<ArgumentException>(() => Sets.Evaluate(Pallets, voices, new[] { "" }, Empty));
            Assert.Throws<ArgumentException>(() => Sets.Evaluate(Pallets, voices, Empty, new[] { " p" }));
        }

        [Test]
        public void RepeatableWithoutReorderingOrAliasingInputs()
        {
            var required = new[] { "z", "A", "a" };
            var voices = new[] { new Sets.Voice("z", required), new Sets.Voice("A", new[] { "b" }) };
            var received = new[] { "b", "A" };
            var held = new[] { "z", "a" };
            var first = Sets.Evaluate(Pallets, voices, received, held).Result;
            var second = Sets.Evaluate(Pallets, voices, received, held).Result;
            CollectionAssert.AreEqual(first.Ready, second.Ready);
            CollectionAssert.AreEqual(first.Blocked[0].Held, second.Blocked[0].Held);
            CollectionAssert.AreEqual(new[] { "z", "A", "a" }, required);
            Assert.AreEqual("z", voices[0].Id);
            CollectionAssert.AreEqual(new[] { "b", "A" }, received);
            CollectionAssert.AreEqual(new[] { "z", "a" }, held);
            held[0] = "changed";
            CollectionAssert.AreEqual(new[] { "a", "z" }, first.Blocked[0].Held);
        }
    }
}
