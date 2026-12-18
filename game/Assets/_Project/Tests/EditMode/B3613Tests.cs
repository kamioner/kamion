using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CableReelReuseGrade;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and lengths are synthetic.
    public class B3613Tests
    {
        private static readonly Limit[] Limits =
        {
            new Limit("K", "S", 100), new Limit("K", "M", 120),
            new Limit("K", "L", 200), new Limit("X", "S", 300)
        };

        [Test]
        public void ExactFitThenBlocked()
        {
            var reels = new[] { new Reel("A", "L", true, true), new Reel("B", "M", true, true),
                new Reel("C", "S", true, true), new Reel("D", "S", true, false) };
            var first = Select(Feature.Pallets, "K", 100, Limits, reels);
            Assert.AreEqual(Verdict.Compatible, first.Fit);
            Assert.AreEqual(Outcome.Selected, first.Status);
            Assert.AreEqual("C", first.ReelId);
            Assert.AreEqual(100, first.CapacityMeters);
            reels[2] = new Reel("C", "S", false, true);
            var next = Select(Feature.Pallets, "K", 100, Limits, reels);
            Assert.AreEqual(Outcome.Selected, next.Status);
            Assert.AreEqual("B", next.ReelId);
            Assert.AreEqual(120, next.CapacityMeters);
            Assert.AreEqual("A", reels[0].Id);
            Assert.IsTrue(reels[1].IsFree);
        }

        [Test]
        public void OrdinalTieInEitherOrder()
        {
            var a = new Reel("a", "M", true, true);
            var z = new Reel("Z", "M", true, true);
            Assert.AreEqual("Z", Select(Feature.Pallets, "K", 101, Limits, new[] { a, z }).ReelId);
            Assert.AreEqual("Z", Select(Feature.Pallets, "K", 101, Limits, new[] { z, a }).ReelId);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Select(null, null, 0, null, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, unknown.Status);
            var incompatible = Select(Feature.None, null, 0, null, null);
            Assert.AreEqual(Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, incompatible.Status);
        }

        [Test]
        public void MissingTypeDiffersFromNoEligibleReel()
        {
            var reels = new[] { new Reel("A", "S", true, true), new Reel("B", "U", true, true) };
            Assert.AreEqual(Outcome.MissingCableType, Select(Feature.Pallets, "Y", 101, Limits, reels).Status);
            var none = Select(Feature.Pallets, "K", 101, Limits, reels);
            Assert.AreEqual(Outcome.NoReel, none.Status);
            Assert.IsNull(none.ReelId);
            Assert.AreEqual("A", Select(Feature.Pallets, "X", 101, Limits, reels).ReelId);
            Assert.AreEqual(Outcome.NoReel, Select(Feature.Pallets, "K", 1, Limits, new Reel[0]).Status);
        }

        [Test]
        public void InvalidRequestsAndLimits()
        {
            var empty = new Reel[0];
            const Feature p = Feature.Pallets;
            Assert.AreEqual(Outcome.InvalidData, Select(p, " ", 1, Limits, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(p, "K", 0, Limits, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(p, "K", 1, null, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(p, "K", 1, Limits, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(p, "K", 1, new[] { Limits[0], Limits[0] }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(p, "K", 1, new[] { new Limit("K", "S", -1) }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(p, "K", 1, new[] { new Limit("K", "", 1) }, empty).Status);
        }

        [Test]
        public void ValidateEvenAfterExactFit()
        {
            var good = new Reel("A", "S", true, true);
            var duplicate = new Reel("A", "M", false, false);
            var bad = Select(Feature.Pallets, "K", 100, Limits, new[] { good, duplicate });
            Assert.AreEqual(Outcome.InvalidData, bad.Status);
            Assert.IsNull(bad.ReelId);
            Assert.AreEqual(Outcome.InvalidData, Select(Feature.Pallets, "K", 100, Limits,
                new[] { good, new Reel(" ", "M", true, true) }).Status);
        }

        [Test]
        public void MaximumLengthIsInclusive()
        {
            var result = Select(Feature.Pallets, "K", int.MaxValue,
                new[] { new Limit("K", "S", int.MaxValue) }, new[] { new Reel("A", "S", true, true) });
            Assert.AreEqual("A", result.ReelId);
            Assert.AreEqual(int.MaxValue, result.CapacityMeters);
        }
    }
}
