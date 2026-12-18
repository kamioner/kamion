using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraPallet;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // B-4504: all scenario values are WORKING_VALUE.
    public class B4504Tests
    {
        const Feature P = Feature.Pallets;

        [Test]
        public void ExactLimitsAndOrder()
        {
            var input = new[] { new Case("z", 40, 30), new Case("A", 55, 60), new Case("a", 20, 10) };
            var r = Plan(P | Feature.Refrigeration, input, 100, 100, 10, 5);
            Assert.That(r.Fit, Is.EqualTo(Verdict.Compatible));
            Assert.That(r.Status, Is.EqualTo(Outcome.Planned));
            Assert.That(r.Groups.Count, Is.EqualTo(2));
            Assert.That(r.Groups[0].CaseIds, Is.EqualTo(new[] { "z", "A" }));
            Assert.That(r.Groups[0].SpareMm, Is.Zero);
            Assert.That(r.Groups[0].SpareG, Is.Zero);
            Assert.That(r.Groups[1].CaseIds, Is.EqualTo(new[] { "a" }));
            Assert.That(r.Groups[1].SpareMm, Is.EqualTo(80));
            Assert.That(r.Groups[1].SpareG, Is.EqualTo(80));
            Assert.That(input[0].Id, Is.EqualTo("z"));
        }

        [TestCase(46, 1)]
        [TestCase(1, 41)]
        public void OneOverEitherLimit(long length, long mass)
        {
            var r = Plan(P, new[] { new Case("x", 50, 50), new Case("y", length, mass) }, 100, 100, 10, 5);
            Assert.That(r.Groups.Count, Is.EqualTo(2));
            Assert.That(r.Groups[1].SpareMm, Is.EqualTo(100 - length));
            Assert.That(r.Groups[1].SpareG, Is.EqualTo(90 - mass));
        }

        [TestCase(1, 91)]
        [TestCase(101, 1)]
        [TestCase(1, long.MaxValue)]
        public void ImpossibleSingle(long length, long mass)
        {
            var r = Plan(P, new[] { new Case("x", length, mass) }, 100, 100, 10, 5);
            Assert.That(r.Status, Is.EqualTo(Outcome.Infeasible));
            Assert.That(r.Groups, Is.Null);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase(Feature.None, Verdict.Incompatible)]
        [TestCase((Feature)8, Verdict.Unknown)]
        public void GateBeforeValidation(Feature? declared, Verdict expected)
        {
            var r = Plan(declared, null, 0, 0, -1, -1);
            Assert.That(r.Fit, Is.EqualTo(expected));
            Assert.That(r.Status, Is.EqualTo(Outcome.Blocked));
            Assert.That(r.Groups, Is.Null);
        }

        [TestCase(null, 1, 1)]
        [TestCase(" ", 1, 1)]
        [TestCase("", 1, 1)]
        [TestCase("x", 1, 1)]
        [TestCase("y", 0, 1)]
        [TestCase("y", 1, -1)]
        public void InvalidEvenAfterOversize(string id, long length, long mass)
        {
            var r = Plan(P, new[] { new Case("x", 101, 1), new Case(id, length, mass) }, 100, 100, 0, 0);
            Assert.That(r.Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(r.Groups, Is.Null);
        }

        [TestCase(0, 1, 0, 0)]
        [TestCase(1, 0, 0, 0)]
        [TestCase(1, 1, -1, 0)]
        [TestCase(1, 1, 0, -1)]
        public void InvalidLimits(long length, long gross, long tare, long gap)
        {
            Assert.That(Plan(P, Array.Empty<Case>(), length, gross, tare, gap).Status, Is.EqualTo(Outcome.InvalidData));
        }

        [Test]
        public void EmptyAndMissing()
        {
            Assert.That(Plan(P, null, 1, 1, 0, 0).Status, Is.EqualTo(Outcome.InvalidData));
            Assert.That(Plan(P, Array.Empty<Case>(), 1, 1, 0, 0).Groups.Count, Is.Zero);
        }

        [Test]
        public void ExtremeGapAndMass()
        {
            const long max = long.MaxValue;
            var input = new[] { new Case("x", 1, 1), new Case("y", 1, 1) };
            Assert.That(Plan(P, input, max, max, 0, max).Groups.Count, Is.EqualTo(2));
            Assert.That(Plan(P, input, max, max, max - 1, 0).Groups.Count, Is.EqualTo(2));
        }
    }
}
