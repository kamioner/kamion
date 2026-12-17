using System;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.PickupPairs;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2307Tests
    {
        // WORKING_VALUE
        private const Feature P = Feature.Pallets;
        private static readonly Batch z = new Batch("z", "X");
        private static readonly Batch a = new Batch("A", "Y");
        private static readonly Batch[] old = { z };
        private static readonly Batch[] next = { a };
        private static readonly Batch[] empty = Array.Empty<Batch>();
        private static readonly Pair[] rules = { new Pair("Y", "X"), new Pair("Y", "X"), new Pair("X", "Y") };

        private static Batch[] Many()
        {
            var batches = new Batch[65537];
            for (int i = 0; i < batches.Length; i++)
                batches[i] = new Batch(i.ToString(), "X");
            return batches;
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = PickupPairs.Check(null, old, next, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Unknown));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void NoPallets()
        {
            var result = PickupPairs.Check(Feature.None, old, next, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Incompatible));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void ReversedCopies()
        {
            var result = PickupPairs.Check(P, old, next, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Conflict));
            Assert.That(result.Conflicts, Is.EqualTo(new[] { new Pair("A", "z") }));
        }

        [Test]
        public void TwoNew()
        {
            var result = PickupPairs.Check(P, empty, new[] { z, a }, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Conflict));
            Assert.That(result.Conflicts, Is.EqualTo(new[] { new Pair("A", "z") }));
        }

        [Test]
        public void OldOnly()
        {
            var result = PickupPairs.Check(P, new[] { z, a }, new[] { new Batch("Q", "Z") }, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Clear));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void Allowed()
        {
            var result = PickupPairs.Check(P, old, next, Array.Empty<Pair>());
            Assert.That(result.Status, Is.EqualTo(Verdict.Clear));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void MissingRules()
        {
            var result = PickupPairs.Check(P, old, next, null);
            Assert.That(result.Status, Is.EqualTo(Verdict.Unknown));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void DuplicateId()
        {
            var result = PickupPairs.Check(P, old, old, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Invalid));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void BlankGroup()
        {
            var result = PickupPairs.Check(P, old, new[] { new Batch("C", " ") }, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Invalid));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void BadRule()
        {
            var result = PickupPairs.Check(P, old, next, new Pair[1]);
            Assert.That(result.Status, Is.EqualTo(Verdict.Invalid));
            Assert.That(result.Conflicts, Is.Empty);
        }

        [Test]
        public void Ordinal()
        {
            var result = PickupPairs.Check(P, old, new[] { a, new Batch("B", "X"), new Batch("a", "Y") }, rules);
            Assert.That(result.Status, Is.EqualTo(Verdict.Conflict));
            Assert.That(result.Conflicts, Is.EqualTo(new[] { new Pair("A", "B"), new Pair("A", "z"), new Pair("B", "a"), new Pair("a", "z") }));
        }

        [Test]
        public void SameGroup()
        {
            var result = PickupPairs.Check(P, old, new[] { new Batch("D", "X"), new Batch("C", "X") }, new[] { new Pair("X", "X") });
            Assert.That(result.Status, Is.EqualTo(Verdict.Conflict));
            Assert.That(result.Conflicts, Is.EqualTo(new[] { new Pair("C", "D"), new Pair("C", "z"), new Pair("D", "z") }));
        }

        [Test]
        public void Overflow()
        {
            var result = PickupPairs.Check(P, empty, Many(), new[] { new Pair("X", "X") });
            Assert.That(result.Status, Is.EqualTo(Verdict.Overflow));
            Assert.That(result.Conflicts, Is.Empty);
        }
    }
}
