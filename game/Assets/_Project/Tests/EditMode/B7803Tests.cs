using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MiniGolfArch;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    public sealed class B7803Tests
    {
        // WORKING_VALUE: dimensions in mm, tare in g.
        static readonly Size Arch = new Size(80, 40, 60);
        static readonly Size Straight = new Size(90, 50, 70);
        static readonly Size Turned = new Size(50, 90, 70);

        [Test]
        public void LightestEmptyFitsExactlyAfterTurn()
        {
            var boxes = new[] {
                new Crate("busy", Straight, 1, false),
                new Crate("wide", Straight, 20, true),
                new Crate("light", Turned, 10, true)
            };
            var before = (Crate[])boxes.Clone();
            var result = Choose(Feature.Pallets, Arch, 5, boxes);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual(before[2], result.Selected);
            Assert.AreEqual(Orientation.QuarterTurn, result.Rotation);
            Assert.AreEqual(result, Choose(Feature.Pallets, Arch, 5, boxes));
            Assert.AreEqual(before, boxes);
        }

        [Test]
        public void StraightThenOrdinalBreakMassTies()
        {
            var boxes = new[] {
                new Crate("A", Turned, 10, true),
                new Crate("a", Straight, 10, true),
                new Crate("Z", new Size(90, 90, 70), 10, true)
            };
            var result = Choose(Feature.Pallets | Feature.LooseBulk, Arch, 5, boxes);
            Assert.AreEqual("Z", result.Selected.Value.Id);
            Assert.AreEqual(Orientation.Straight, result.Rotation);
            System.Array.Reverse(boxes);
            Assert.AreEqual(result, Choose(Feature.Pallets, Arch, 5, boxes));
        }

        [Test]
        public void LowLidCannotBeFixedByTipping()
        {
            var result = Choose(Feature.Pallets, Arch, 5,
                new[] { new Crate("L", new Size(90, 70, 69), 1, true) });
            Assert.AreEqual(Outcome.NoFit, result.Status);
            Assert.AreEqual(null, result.Selected);
            Assert.AreEqual(null, result.Rotation);
        }

        [Test]
        public void BothBaseAxesNeedFullClearance()
        {
            var boxes = new[] {
                new Crate("W", new Size(49, 90, 70), 1, true),
                new Crate("D", new Size(50, 89, 70), 2, true)
            };
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, Arch, 5, boxes).Status);
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, Arch, 0, new Crate[0]).Status);
        }

        [Test]
        public void ExtremeDimensionsDoNotWrap()
        {
            var max = new Size(int.MaxValue, int.MaxValue, int.MaxValue);
            var boxes = new[] { new Crate("M", max, long.MaxValue, true) };
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, max, 1, boxes).Status);
            Assert.AreEqual(Outcome.NoFit, Choose(Feature.Pallets, Arch, int.MaxValue, boxes).Status);
            Assert.AreEqual(Outcome.Selected, Choose(Feature.Pallets, max, 0, boxes).Status);
        }

        [Test]
        public void RejectsInvalidRequest()
        {
            var empty = new Crate[0];
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, Arch, 0, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, Arch, -1, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, default, 0, empty).Status);
        }

        [Test]
        public void BadDefinitionInvalidatesEarlierMatch()
        {
            var first = new Crate("X", Straight, 1, true);
            foreach (var bad in new[] {
                new Crate("X", Turned, 2, false),
                new Crate(" ", Straight, 1, true),
                new Crate(null, Straight, 1, true),
                new Crate("Y", Straight, 0, true),
                new Crate("Y", new Size(90, -1, 70), 1, false)
            })
            {
                var result = Choose(Feature.Pallets, Arch, 5, new[] { first, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.AreEqual(null, result.Selected);
                Assert.AreEqual(null, result.Rotation);
            }
        }

        [Test]
        public void CargoVerdictPrecedesValidation()
        {
            foreach (var feature in new Feature?[] { null, (Feature)8, Feature.None, Feature.Refrigeration })
            {
                var expected = feature == null || feature == (Feature)8 ? Verdict.Unknown : Verdict.Incompatible;
                var result = Choose(feature, default, -1, null);
                Assert.AreEqual(expected, result.Verdict);
                Assert.AreEqual(null, result.Status);
                Assert.AreEqual(null, result.Selected);
                Assert.AreEqual(null, result.Rotation);
            }
        }
    }
}
