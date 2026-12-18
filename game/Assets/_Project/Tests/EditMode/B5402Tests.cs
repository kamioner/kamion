using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PipeCaseChoice;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public class B5402Tests
    {
        // WORKING_VALUE: pipe and case dimensions in mm.
        static readonly Dimensions Pipe = new Dimensions(1000, 100, 80);
        static readonly Dimensions Inner = new Dimensions(1020, 110, 86);
        static readonly Dimensions Pads = new Dimensions(10, 5, 3);
        static readonly Dimensions Outer = new Dimensions(1100, 120, 100);

        static Case Box(string id) => new Case(id, Inner, Outer, Pads);

        [Test]
        public void PicksSmallestExteriorAmongFitsWithoutChangingOrder()
        {
            var cases = new[]
            {
                new Case("A", Pipe, Inner, Pads),
                new Case("B", Pipe, new Dimensions(1050, 200, 100), default),
                Box("C")
            };
            var before = (Case[])cases.Clone();
            var result = Choose(Feature.Pallets | Feature.Refrigeration, Pipe, cases);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual("C", result.Choice.Value.CaseId);
            Assert.AreEqual(13200000L, result.Choice.Value.OuterVolumeMm3);
            Assert.AreEqual(before, cases);
        }

        [Test]
        public void ExactContactAndOrdinalTieAreRepeatable()
        {
            var cases = new[] { Box("a"), Box("Z") };
            Assert.AreEqual("Z", Choose(Feature.Pallets, Pipe, cases).Choice.Value.CaseId);
            Assert.AreEqual("Z", Choose(Feature.Pallets, Pipe, cases).Choice.Value.CaseId);
            Array.Reverse(cases);
            Assert.AreEqual("Z", Choose(Feature.Pallets, Pipe, cases).Choice.Value.CaseId);
        }

        [TestCase(1001, 100, 80)]
        [TestCase(1000, 101, 80)]
        [TestCase(1000, 100, 81)]
        [TestCase(100, 1000, 80)]
        public void RejectsOneMillimetreShortfallOrRotation(int length, int width, int height)
        {
            var result = Choose(Feature.Pallets, new Dimensions(length, width, height), new[] { Box("A") });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.IsNull(result.Choice);
        }

        [Test]
        public void GatePrecedesInputValidation()
        {
            var missing = Choose(null, default, null);
            Assert.AreEqual(Verdict.Unknown, missing.Status);
            Assert.IsNull(missing.Choice);
            var unknown = Choose((Feature)9, default, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Choice);
            var blocked = Choose(Feature.None, default, null);
            Assert.AreEqual(Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Choice);
        }

        [Test]
        public void NoUsableSpaceIsInfeasible()
        {
            Assert.IsNull(Choose(Feature.Pallets, Pipe, Array.Empty<Case>()).Choice);
            var full = new Case("A", Inner, Outer, new Dimensions(int.MaxValue, 0, 0));
            Assert.IsNull(Choose(Feature.Pallets, Pipe, new[] { full }).Choice);
        }

        [Test]
        public void InvalidDataCannotHideBehindValidMatch()
        {
            const Feature p = Feature.Pallets;
            Assert.Throws<ArgumentNullException>(() => Choose(p, Pipe, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, default, new[] { Box("A") }));
            Assert.Throws<ArgumentException>(() => Choose(p, Pipe, new[] { Box("A"), Box("A") }));
            Assert.Throws<ArgumentException>(() => Choose(p, Pipe, new[] { Box(" ") }));
            Assert.Throws<ArgumentException>(() => Choose(p, Pipe, new[] { Box(null) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, Pipe, new[] { new Case("A", Inner, Pipe, Pads) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, Pipe, new[] { new Case("A", default, Outer, Pads) }));
            var negative = new Case("A", Inner, Outer, new Dimensions(0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(p, Pipe, new[] { negative }));
        }

        [Test]
        public void VolumeUsesCheckedInt64()
        {
            var large = new Case("L", Inner, new Dimensions(50000, 50000, 100), Pads);
            Assert.AreEqual(250000000000L, Choose(Feature.Pallets, Pipe, new[] { large }).Choice.Value.OuterVolumeMm3);
            var huge = new Case("H", Inner, new Dimensions(int.MaxValue, int.MaxValue, 100), Pads);
            Assert.Throws<OverflowException>(() => Choose(Feature.Pallets, Pipe, new[] { large, huge }));
        }
    }
}
