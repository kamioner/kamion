using Game.Gameplay;
using NUnit.Framework;
using Status = Game.Gameplay.BayBestUse.Status;

namespace Game.Tests.EditMode
{
    public class B1507Tests
    {
        // WORKING_VALUE, metres.
        [Test]
        public void MinimumKeepsFirstExactFitAndPreservesInput()
        {
            var bays = new[] {
                ("large", 15d, 4d, true), ("busy", 10d, 3d, false),
                ("narrow", 12d, 2.5d, true), ("first", 11d, 3d, true),
                ("second", 11d, 3d, true)
            };
            var snapshot = bays.Clone();
            Assert.IsTrue(TruckBayFit.Fits(11, 3, 10, 2, 1));
            Assert.AreEqual((Status.Selected, "first", 33d), BayBestUse.Select(bays, 10, 2, 1));
            Assert.AreEqual(snapshot, bays);
        }

        [Test]
        public void OccupiedFitIsSkippedAndNoFreeDiffersFromNoFit()
        {
            var busy = ("busy", 11d, 3d, false);
            var bays = new[] { busy, ("large", 15d, 4d, true) };
            Assert.AreEqual((Status.Selected, "large", 60d), BayBestUse.Select(bays, 10, 2, 1));
            Assert.AreEqual(Status.NoFree, BayBestUse.Select(new[] { busy }, 10, 2, 1).status);
            Assert.AreEqual(Status.NoFree, BayBestUse.Select(
                System.Array.Empty<(string,double,double,bool)>(), 10, 2, 1).status);
            Assert.AreEqual(Status.NoFit, BayBestUse.Select(
                new[] { ("narrow", 12d, 2.5d, true) }, 10, 2, 1).status);
        }

        [Test]
        public void InvalidInputReturnsNoPartialSelection()
        {
            var valid = ("large", 15d, 4d, true);
            var invalid = (Status.InvalidInput, (string)null, 0d);
            Assert.AreEqual(invalid, BayBestUse.Select(null, 10, 2, 1));
            Assert.AreEqual(invalid, BayBestUse.Select(new[] { valid }, 10, 2, -1));
            Assert.AreEqual(invalid, BayBestUse.Select(new[] { valid }, 10, 2, double.NaN));
            Assert.AreEqual(invalid, BayBestUse.Select(
                new[] { valid, (" ", 11d, 3d, true) }, 10, 2, 1));
            Assert.AreEqual(invalid, BayBestUse.Select(
                new[] { ("x", double.MaxValue, 3d, true) }, 10, 2, 1));
        }
    }
}
