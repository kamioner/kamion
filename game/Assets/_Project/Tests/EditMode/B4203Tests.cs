using System;
using Game.Gameplay;
using NUnit.Framework;
using Pair = Game.Gameplay.ApiarySeal.Pair;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic drum and seal IDs.
    public class B4203Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Pair[] Manifest => new[] { new Pair("b", "2"), new Pair("A", "1") };

        [Test]
        public void RepeatedScanPassesWithoutChangingInputs()
        {
            var manifest = Manifest;
            var scans = new[] { manifest[1], manifest[0], manifest[1] };
            var result = ApiarySeal.Check(Pallets | CargoFit.Feature.LooseBulk, manifest, scans);
            Assert.That(result.Fit, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(result.Passed, Is.True);
            Assert.That(manifest, Is.EqualTo(Manifest));
            Assert.That(scans, Is.EqualTo(new[] { Manifest[1], Manifest[0], Manifest[1] }));
        }

        [Test]
        public void SwapIsTwoSubstitutionsWithoutReuse()
        {
            var a = new Pair("A", "2");
            var b = new Pair("b", "1");
            var result = ApiarySeal.Check(Pallets, Manifest, new[] { b, a, b });
            Assert.That(result.Passed, Is.False);
            Assert.That(result.Substitutions, Is.EqualTo(new[] { a, b }));
            Assert.That(result.SharedSeals, Is.Empty);
            Assert.That(result.Missing, Is.Empty);
        }

        [Test]
        public void CorrectScanDoesNotEraseConflictsOrForeignReuse()
        {
            var result = ApiarySeal.Check(Pallets, Manifest, new[]
            {
                new Pair("z", "2"), new Pair("A", "3"), new Pair("Z", "2"),
                new Pair("A", "2"), new Pair("A", "1"), new Pair("A", "2")
            });
            Assert.That(result.Missing, Is.EqualTo(new[] { "b" }));
            Assert.That(result.Foreign, Is.EqualTo(new[] { "Z", "z" }));
            Assert.That(result.Substitutions, Is.EqualTo(new[] { new Pair("A", "2"), new Pair("A", "3") }));
            Assert.That(result.SharedSeals, Is.EqualTo(new[] { "2" }));
            Assert.That(result.ConflictingDrums, Is.EqualTo(new[] { "A" }));
            Assert.That(result.Passed, Is.False);
        }

        [Test]
        public void NoScansMeansAllMissing()
        {
            var result = ApiarySeal.Check(Pallets, Manifest, Array.Empty<Pair>());
            Assert.That(result.Missing, Is.EqualTo(new[] { "A", "b" }));
            Assert.That(result.Passed, Is.False);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = ApiarySeal.Check(null, null, null);
            var incompatible = ApiarySeal.Check(CargoFit.Feature.None, null, null);
            Assert.That(unknown.Fit, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(incompatible.Fit, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(unknown.Passed, Is.False);
            Assert.That(incompatible.Passed, Is.False);
        }

        [Test]
        public void RejectsDuplicateDefinitions()
        {
            var first = Manifest[0];
            foreach (var other in new[] { first, new Pair("b", "3"), new Pair("C", "2") })
                Assert.Throws<ArgumentException>(() =>
                    ApiarySeal.Check(Pallets, new[] { first, other }, Manifest));
        }

        [Test]
        public void RejectsInvalidInputs()
        {
            Assert.Throws<ArgumentNullException>(() => ApiarySeal.Check(Pallets, null, Manifest));
            Assert.Throws<ArgumentNullException>(() => ApiarySeal.Check(Pallets, Manifest, null));
            foreach (var pair in new[] { new Pair("", "1"), new Pair("b", " "), default(Pair) })
            {
                Assert.Throws<ArgumentException>(() => ApiarySeal.Check(Pallets, new[] { pair }, Manifest));
                Assert.Throws<ArgumentException>(() => ApiarySeal.Check(Pallets, Manifest, new[] { pair }));
            }
        }
    }
}
