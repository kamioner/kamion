using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.StageTourDoor;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions in mm.
    public class B3204Tests
    {
        [Test]
        public void ExactQuarterTurnRequiresConsent()
        {
            var doors = new[] { ("B", 900, 2050), ("C", 899, 2050), ("D", 900, 2049) };
            var fit = Check(Feature.Pallets, 1200, 800, 2000, 50, 50, true, doors);
            Assert.AreEqual(Outcome.Success, fit.Status);
            Assert.AreEqual(1, fit.Matches.Count);
            Assert.AreEqual(("B", Orientation.QuarterTurn), fit.Matches[0]);
            var denied = Check(Feature.Pallets, 1200, 800, 2000, 50, 50, false, doors);
            Assert.AreEqual(Outcome.Infeasible, denied.Status);
            Assert.AreEqual(0, denied.Matches.Count);
        }

        [Test]
        public void ReturnsAllOrientationsInOrdinalOrderWithoutSortingInput()
        {
            var doors = new[] { ("a", 800, 2000), ("Z", 1200, 2000) };
            var fit = Check(Feature.Pallets, 1200, 800, 2000, 0, 0, true, doors);
            Assert.AreEqual(3, fit.Matches.Count);
            Assert.AreEqual(("Z", Orientation.Straight), fit.Matches[0]);
            Assert.AreEqual(("Z", Orientation.QuarterTurn), fit.Matches[1]);
            Assert.AreEqual(("a", Orientation.QuarterTurn), fit.Matches[2]);
            Assert.AreEqual("a", doors[0].Item1);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, 0, 0, 0, 0, 0, false, null);
            var missing = Check(Feature.None, 0, 0, 0, 0, 0, false, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Matches.Count);
            Assert.AreEqual(Outcome.Incompatible, missing.Status);
            Assert.AreEqual(0, missing.Matches.Count);
        }

        [Test]
        public void RejectsInvalidDataAndDiscardsPartialMatches()
        {
            var doors = new[] { ("A", 900, 2050) };
            var duplicate = Check(Feature.Pallets, 800, 800, 2000, 0, 0, false, new[] { doors[0], doors[0] });
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.AreEqual(0, duplicate.Matches.Count);
            Assert.AreEqual(Outcome.InvalidData, Check(Feature.Pallets, 800, 800, 2000, 0, 0, false, new[] { (" ", 900, 2050) }).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Feature.Pallets, 800, 800, 2000, -1, 0, false, doors).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Feature.Pallets, 800, 800, 2000, int.MaxValue, 0, false, doors).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Feature.Pallets, 800, 800, int.MaxValue, 0, 1, false, doors).Status);
            Assert.AreEqual(Outcome.InvalidData, Check(Feature.Pallets, 800, int.MaxValue, 2000, 1, 0, true, doors).Status);
        }
    }
}
