using System;
using Game.Gameplay;
using NUnit.Framework;
using Audit = Game.Gameplay.OrchardBudAudit;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic batch IDs, observations and contract limits.
    public sealed class B8113Tests
    {
        [Test]
        public void MultipleDefectsAtLimitAreAcceptedAndRepeatable()
        {
            var batch = new[] { "b", "A", "a" };
            var events = new[] { ("a", false), ("A", true), ("A", true), ("A", false) };
            var original = events.Clone();
            var first = Audit.Check(Feature.Pallets | Feature.Refrigeration, batch, events, 2, 5000);
            Assert.That(first.Status, Is.EqualTo(Verdict.Compatible));
            var result = first.Audit.Value;
            Assert.That(result.Sampled, Is.EqualTo(2));
            Assert.That(result.Damaged, Is.EqualTo(1));
            Assert.That(result.DamagePercent, Is.EqualTo(50m));
            Assert.That(result.Decision, Is.EqualTo(Audit.Decision.Accepted));
            Assert.That(Audit.Check(Feature.Pallets | Feature.Refrigeration, batch, events, 2, 5000),
                Is.EqualTo(first));
            Assert.That(batch, Is.EqualTo(new[] { "b", "A", "a" }));
            Assert.That(events, Is.EqualTo(original));
        }

        [TestCase(3333, Audit.Decision.HoldDamage)]
        [TestCase(3334, Audit.Decision.Accepted)]
        public void FractionalBasisPointsAreComparedExactly(int limit, Audit.Decision expected)
        {
            var result = Audit.Check(Feature.Pallets, new[] { "a", "b", "c" },
                new[] { ("a", true), ("b", false), ("c", false) }, 3, limit);
            Assert.That(result.Audit.Value.Decision, Is.EqualTo(expected));
        }

        [Test]
        public void EmptySampleHasNoPercentage()
        {
            var result = Audit.Check(Feature.Pallets, new[] { "a" },
                Array.Empty<(string, bool)>(), 1, 0).Audit.Value;
            Assert.That(result.Decision, Is.EqualTo(Audit.Decision.HoldSmallSample));
            Assert.That(result.DamagePercent, Is.Null);
            Assert.That(result.Sampled, Is.Zero);
        }

        [TestCase(2)]
        [TestCase(int.MaxValue)]
        public void RepeatedObservationsCannotMeetMinimum(int minimum)
        {
            var result = Audit.Check(Feature.Pallets, new[] { "a", "b" },
                new[] { ("a", false), ("a", true) }, minimum, 0).Audit.Value;
            Assert.That(result.Decision, Is.EqualTo(Audit.Decision.HoldSmallSample));
            Assert.That(result.Damaged, Is.EqualTo(1));
        }

        [Test]
        public void SampleLargerThanBatchContainsForeignTree()
        {
            Assert.Throws<ArgumentException>(() => Audit.Check(Feature.Pallets, new[] { "a" },
                new[] { ("a", false), ("A", true) }, 1, 10000));
        }

        [Test]
        public void RejectsMalformedDefinitionsAndReferences()
        {
            var events = new[] { ("a", false) };
            var batch = new[] { "a" };
            Assert.Throws<ArgumentNullException>(() => Audit.Check(Feature.Pallets, null, events, 1, 0));
            Assert.Throws<ArgumentNullException>(() => Audit.Check(Feature.Pallets, batch, null, 1, 0));
            Assert.Throws<ArgumentException>(() => Audit.Check(Feature.Pallets, Array.Empty<string>(), events, 1, 0));
            Assert.Throws<ArgumentException>(() => Audit.Check(Feature.Pallets, new[] { "a", "a" }, events, 1, 0));
            Assert.Throws<ArgumentException>(() => Audit.Check(Feature.Pallets, new[] { " " }, events, 1, 0));
            Assert.Throws<ArgumentException>(() => Audit.Check(Feature.Pallets, batch,
                new[] { ((string)null, true) }, 1, 0));
        }

        [TestCase(0, 0)]
        [TestCase(-1, 0)]
        [TestCase(1, -1)]
        [TestCase(1, 10001)]
        public void RejectsInvalidContract(int minimum, int limit)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Audit.Check(Feature.Pallets,
                new[] { "a" }, new[] { ("a", false) }, minimum, limit));
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)9, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        public void CargoGatePrecedesValidation(Feature? declared, Verdict expected)
        {
            var result = Audit.Check(declared, null, null, 0, -1);
            Assert.That(result.Status, Is.EqualTo(expected));
            Assert.That(result.Audit, Is.Null);
        }

        [Test]
        public void LargeBatchProductsExceedIntRange()
        {
            int size = int.MaxValue / 10000 + 1;
            var batch = new string[size];
            var events = new (string, bool)[size];
            for (int i = 0; i < size; i++)
            {
                batch[i] = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
                events[i] = (batch[i], true);
            }
            Assert.That(Audit.Check(Feature.Pallets, batch, events, size, 9999).Audit.Value.Decision,
                Is.EqualTo(Audit.Decision.HoldDamage));
            Assert.That(Audit.Check(Feature.Pallets, batch, events, size, 10000).Audit.Value.Decision,
                Is.EqualTo(Audit.Decision.Accepted));
        }
    }
}
