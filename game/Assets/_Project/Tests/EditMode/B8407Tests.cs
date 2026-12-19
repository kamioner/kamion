using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmSealTrail;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional seal numbers, event IDs and simulation minutes.
    public class B8407Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        static void Verify(Entry[] entries, string seal, Issue issue = Issue.None, string id = null)
        {
            var result = Evaluate(Pallets, "A", entries);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(seal, result.Result.Value.LastTrustedSeal);
            Assert.AreEqual(issue, result.Result.Value.Failure);
            Assert.AreEqual(id, result.Result.Value.FirstFailureId);
        }

        [Test]
        public void EmptyAndValidTrails()
        {
            Verify(Array.Empty<Entry>(), "A");
            Verify(new[] {
                new Entry("z", 0, "A"),
                new Entry("b", 1440, "A", "B", true),
                new Entry("a", long.MaxValue, "B")
            }, "B");
        }

        [Test]
        public void ReuseOfInitialSealStopsBeforeLaterMismatch()
        {
            Verify(new[] {
                new Entry("1", 1, "A", "B", true),
                new Entry("2", 2, "B", "A", true),
                new Entry("3", 3, "X")
            }, "B", Issue.ReusedSeal, "2");
        }

        [Test]
        public void CurrentAndRetiredSealsAreUnavailable()
        {
            Verify(new[] { new Entry("x", 0, "A", "A", true) }, "A", Issue.ReusedSeal, "x");
            Verify(new[] {
                new Entry("1", 1, "A", "B", true),
                new Entry("2", 2, "B", "C", true),
                new Entry("3", 3, "C", "B", true)
            }, "C", Issue.ReusedSeal, "3");
        }

        [Test]
        public void WrongObservationOrMissingAuthorizationPreservesSeal()
        {
            Verify(new[] { new Entry("x", 0, "a") }, "A", Issue.SealMismatch, "x");
            Verify(new[] { new Entry("x", 0, "X", "B", true) }, "A", Issue.SealMismatch, "x");
            Verify(new[] { new Entry("x", 0, "A", "B") }, "A", Issue.Unauthorized, "x");
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutChangingInput()
        {
            var entries = new[] { new Entry("a", 9, "B"), new Entry("Z", 9, "A", "B", true) };
            var original = (Entry[])entries.Clone();
            Verify(entries, "B");
            Verify(entries, "B");
            Assert.AreEqual(original[0], entries[0]);
            Assert.AreEqual(original[1], entries[1]);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Evaluate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(false, unknown.Result.HasValue);
            var flags = Evaluate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Fit);
            Assert.AreEqual(false, flags.Result.HasValue);
            var blocked = Evaluate(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Fit);
            Assert.AreEqual(false, blocked.Result.HasValue);
        }

        [Test]
        public void InvalidDataIsRejectedBeforeReplay()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, "A", null));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, " ", Array.Empty<Entry>()));
            void Invalid(params Entry[] entries)
            {
                Assert.Throws<ArgumentException>(() => Evaluate(Pallets, "A", entries));
            }
            Invalid(new Entry("", 0, "A"));
            Invalid(new Entry("x", 0, null));
            Invalid(new Entry("x", 0, "A", " ", true));
            Invalid(new Entry("x", 0, "A", null, true));
            Invalid(new Entry("x", -1, "A"));
            Invalid(new Entry("x", 1, "A"), new Entry("y", 0, "A"));
            Invalid(new Entry("x", 0, "X"), new Entry("x", 1, "A"));
        }
    }
}
