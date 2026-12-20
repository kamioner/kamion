using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardPollinatorGap;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic contract, varieties and distances.
    public sealed class B8103Tests
    {
        private const CargoFit.Feature Load = CargoFit.Feature.Pallets;
        private readonly Variety[] table = { new Variety("A", "B"), new Variety("B") };

        [Test]
        public void DirectionAndInclusiveRangeAtBothEnds()
        {
            var row = new[] { "A", "A", "B", "A", "A" };
            var result = Check(Load, row, table, 2);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { 2 }, result.Gaps);
            Assert.AreEqual(new[] { 0, 2, 4 }, Check(Load, row, table, 1).Gaps);
        }

        [Test]
        public void EndsDoNotWrap()
        {
            Assert.AreEqual(new[] { 0, 2 }, Check(Load, new[] { "B", "A", "A" }, table, 1).Gaps);
        }

        [Test]
        public void SameVarietyRequiresAnotherPosition()
        {
            var rules = new[] { new Variety("A", "A") };
            Assert.AreEqual(new[] { 0 }, Check(Load, new[] { "A" }, rules, 1).Gaps);
            var pair = new[] { "A", "A" };
            Assert.AreEqual(Array.Empty<int>(), Check(Load, pair, rules, 1).Gaps);
            Assert.AreEqual(new[] { 0, 1 }, Check(Load, pair, rules, 0).Gaps);
        }

        [Test]
        public void MaximumRangeDoesNotOverflow()
        {
            Assert.AreEqual(new[] { 1 }, Check(Load, new[] { "A", "B", "A" }, table, int.MaxValue).Gaps);
        }

        [Test]
        public void UnknownSkipsPlanValidation()
        {
            var result = Check(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Gaps);
            var unknown = Check((CargoFit.Feature)128, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Gaps);
        }

        [Test]
        public void IncompatibleSkipsPlanValidation()
        {
            var result = Check(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Gaps);
        }

        [Test]
        public void RejectsInvalidRowAndRange()
        {
            var row = new[] { "A" };
            Assert.Throws<ArgumentNullException>(() => Check(Load, null, table, 1));
            Assert.Throws<ArgumentNullException>(() => Check(Load, row, null, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Load, row, table, -1));
            Assert.Throws<ArgumentException>(() => Check(Load, Array.Empty<string>(), table, 1));
            Assert.Throws<ArgumentException>(() => Check(Load, new[] { "a" }, table, 1));
            Assert.Throws<ArgumentException>(() => Check(Load, new string[] { null }, table, 1));
        }

        [Test]
        public void ValidatesEvenUnusedDefinitions()
        {
            var row = new[] { "A" };
            void Invalid(params Variety[] rules) =>
                Assert.Throws<ArgumentException>(() => Check(Load, row, rules, 1));

            Invalid(new Variety("A"), new Variety("A"));
            Invalid(new Variety("A"), new Variety(" "));
            Invalid(new Variety("A"), new Variety("B", "X"));
            Invalid(new Variety("A"), new Variety("B", "A", "A"));
            Invalid(new Variety("A", null));
            Invalid(new Variety("A", new string[] { null }));
        }

        [Test]
        public void RepeatedCallsPreserveInputsAndPositionOrder()
        {
            var row = new[] { "B", "A", "b" };
            var ids = new[] { "b", "B" };
            var rules = new[] { new Variety("b"), new Variety("A", ids), new Variety("B") };
            var first = Check(Load, row, rules, 1);
            Assert.AreEqual(new[] { 0, 2 }, first.Gaps);
            Assert.AreEqual(first.Gaps, Check(Load, row, rules, 1).Gaps);
            Assert.AreEqual(new[] { "B", "A", "b" }, row);
            Assert.AreEqual(new[] { "b", "B" }, ids);
            Assert.AreEqual("b", rules[0].Id);
        }
    }
}
