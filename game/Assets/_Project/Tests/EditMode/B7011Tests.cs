using System;
using Game.Gameplay;
using NUnit.Framework;
using R = Game.Gameplay.DetourReceipt;
using static Game.Gameplay.DetourReceipt.Decision;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic item and signer IDs.
    public sealed class B7011Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesEventOrderAndInputsAcrossRuns()
        {
            var ids = new[] { "a", "Z", "C", "B", "A", "D" };
            var events = new[] {
                new R.Entry("C", Accept, "s"), new R.Entry("X", Refuse, "s"),
                new R.Entry("B", Refuse, "t"), new R.Entry("A", Accept, "t"),
                new R.Entry("C", Accept, "s"), new R.Entry("B", Refuse, "s")
            };
            var copy = (R.Entry[])events.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = R.Compare(Pallets | CargoFit.Feature.LooseBulk, ids, events);
                Assert.That(result.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
                Assert.That(result.Result.Accepted, Is.EqualTo(new[] { "C", "A" }));
                Assert.That(result.Result.Refused, Is.EqualTo(new[] { "B" }));
                Assert.That(result.Result.Foreign, Is.EqualTo(new[] { "X" }));
                Assert.That(result.Result.Unreported, Is.EqualTo(new[] { "D", "Z", "a" }));
                Assert.That(result.Result.Conflicts, Is.Empty);
            }
            Assert.That(ids, Is.EqualTo(new[] { "a", "Z", "C", "B", "A", "D" }));
            Assert.That(events, Is.EqualTo(copy));
        }

        [Test]
        public void KeepsFirstDecisionAndFlagsEachConflictOnce()
        {
            var report = R.Compare(Pallets, new[] { "A" }, new[] {
                new R.Entry("A", Refuse, "s"), new R.Entry("a", Accept, "s"),
                new R.Entry("a", Refuse, "t"), new R.Entry("A", Accept, "s"),
                new R.Entry("A", Accept, "s")
            }).Result;
            Assert.That(report.Conflicts, Is.EqualTo(new[] { "a", "A" }));
            Assert.That(report.Refused, Is.EqualTo(new[] { "A" }));
            Assert.That(report.Foreign, Is.EqualTo(new[] { "a" }));
            Assert.That(report.Accepted, Is.Empty);
            Assert.That(report.Unreported, Is.Empty);
        }

        [Test]
        public void EmptyProtocolLeavesWholeManifestUnreported()
        {
            var report = R.Compare(Pallets, new[] { "b", "A" }, Array.Empty<R.Entry>()).Result;
            Assert.That(report.Unreported, Is.EqualTo(new[] { "A", "b" }));
            Assert.That(report.Accepted, Is.Empty);
            Assert.That(report.Refused, Is.Empty);
            Assert.That(report.Foreign, Is.Empty);
            Assert.That(report.Conflicts, Is.Empty);
            Assert.That(R.Compare(Pallets, Array.Empty<string>(), Array.Empty<R.Entry>()).Result.Unreported, Is.Empty);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)9, CargoFit.Feature.None })
            {
                var result = R.Compare(feature, null, null);
                Assert.That(result.Status, Is.EqualTo(feature == CargoFit.Feature.None
                    ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown));
                Assert.That(result.Result, Is.Null);
            }
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            var ids = new[] { "A" };
            var empty = Array.Empty<R.Entry>();
            Assert.Throws<ArgumentNullException>(() => R.Compare(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => R.Compare(Pallets, ids, null));
            Assert.Throws<ArgumentException>(() => R.Compare(Pallets, new[] { "A", "A" }, empty));
            foreach (string bad in new[] { null, "", " ", " A", "A\nB" })
            {
                Assert.Throws<ArgumentException>(() => R.Compare(Pallets, new[] { bad }, empty));
                Assert.Throws<ArgumentException>(() => R.Compare(Pallets, ids, new[] { new R.Entry(bad, Accept, "s") }));
                Assert.Throws<ArgumentException>(() => R.Compare(Pallets, ids, new[] { new R.Entry("A", Accept, bad) }));
            }
            Assert.Throws<ArgumentException>(() => R.Compare(Pallets, ids, new[] { new R.Entry("A", 0, "s") }));
        }
    }
}
