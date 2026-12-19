using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.OrchardTieBands;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example dimensions are WORKING_VALUE, in mm.
    public class B8107Tests
    {
        static void Check(Outcome expected, int? lower, int bottom, int top, int width,
            params Zone[] zones)
        {
            var result = FindLowest(Feature.Pallets, bottom, top, width, zones);
            Assert.AreEqual(Verdict.Compatible, result.Verdict);
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(lower, result.LowerMm);
        }

        [Test]
        public void LowestGapIsRepeatableAndInputIsUnchanged()
        {
            var zones = new[] { new Zone("b", 60, 75), new Zone("a", 15, 30) };
            var original = (Zone[])zones.Clone();
            Check(Outcome.Placed, 30, 10, 100, 10, zones);
            Check(Outcome.Placed, 30, 10, 100, 10, zones);
            CollectionAssert.AreEqual(original, zones);
        }

        [Test]
        public void OverlapAndNestedTiesNeverMoveCandidateBack()
        {
            Check(Outcome.Placed, 70, 10, 100, 30, new Zone("z", 25, 35),
                new Zone("A", 25, 70), new Zone("a", 0, 40));
        }

        [Test]
        public void ExactGapTouchesBothExclusions()
        {
            Check(Outcome.Placed, 20, 0, 60, 10, new Zone("a", 0, 20), new Zone("b", 30, 60));
        }

        [Test]
        public void TouchingZonesCoverRack()
        {
            Check(Outcome.NoSpace, null, 10, 60, 1, new Zone("a", 0, 20), new Zone("b", 20, 80));
        }

        [Test]
        public void OutsideZonesDoNotBlockRack()
        {
            Check(Outcome.Placed, 10, 10, 60, 50, new Zone("a", 0, 10), new Zone("b", 60, 80));
        }

        [Test]
        public void WidthCannotWrap()
        {
            Check(Outcome.NoSpace, null, 1, int.MaxValue, int.MaxValue);
            Check(Outcome.Placed, 0, 0, int.MaxValue, int.MaxValue);
        }

        [TestCase(-1, 10, 1)]
        [TestCase(10, 10, 1)]
        [TestCase(10, 9, 1)]
        [TestCase(0, 10, 0)]
        [TestCase(0, 10, -1)]
        public void InvalidDimensions(int bottom, int top, int width)
        {
            Check(Outcome.InvalidData, null, bottom, top, width);
        }

        [Test]
        public void ValidateEvenAfterAnAvailableGap()
        {
            var valid = new Zone("a", 5, 6);
            Check(Outcome.InvalidData, null, 0, 10, 1, null);
            foreach (var bad in new[] { new Zone("a", 7, 9), new Zone(" ", 1, 2),
                new Zone(null, 1, 2), new Zone("b", -1, 2), new Zone("b", 3, 3), new Zone("b", 3, 2) })
                Check(Outcome.InvalidData, null, 0, 10, 1, valid, bad);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            foreach (Feature? declared in new Feature?[] { null, (Feature)9, Feature.None, Feature.LooseBulk })
            {
                var result = FindLowest(declared, 0, 0, 0, null);
                Assert.AreEqual(declared == Feature.None || declared == Feature.LooseBulk
                    ? Verdict.Incompatible : Verdict.Unknown, result.Verdict);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.LowerMm);
            }
        }
    }
}
