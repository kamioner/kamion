using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CableReelRouteReserve;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes and reserves in whole meters.
    public class B3614Tests
    {
        [Test]
        public void MissingDeclaration()
        {
            var result = Evaluate(null,
                null, -1, -1, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.NotCalculated, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void NoPallets()
        {
            var result = Evaluate(CargoFit.Feature.None,
                null, -1, -1, -1, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.NotCalculated, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void SingleSegmentIgnoresNodes()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, 15, 2, 3, long.MaxValue);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Sufficient, result.Status);
            Assert.AreEqual(15L, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void SingleSegmentNeedsEnd()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, 14, 2, 3, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Insufficient, result.Status);
            Assert.AreEqual(15L, result.RequiredMeters);
            Assert.AreEqual("X", result.FirstShortSegmentId);
        }

        [Test]
        public void ExactFit()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("Z", 10), new Segment("A", 20), new Segment("a", 30) }, 73, 2, 3, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Sufficient, result.Status);
            Assert.AreEqual(73L, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void FirstNode()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("Z", 10), new Segment("A", 20), new Segment("a", 30) }, 12, 2, 3, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Insufficient, result.Status);
            Assert.AreEqual(73L, result.RequiredMeters);
            Assert.AreEqual("Z", result.FirstShortSegmentId);
        }

        [Test]
        public void ExactFirstPrefix()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("Z", 10), new Segment("A", 20), new Segment("a", 30) }, 16, 2, 3, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Insufficient, result.Status);
            Assert.AreEqual(73L, result.RequiredMeters);
            Assert.AreEqual("A", result.FirstShortSegmentId);
        }

        [Test]
        public void SecondNode()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("Z", 10), new Segment("A", 20), new Segment("a", 30) }, 36, 2, 3, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Insufficient, result.Status);
            Assert.AreEqual(73L, result.RequiredMeters);
            Assert.AreEqual("A", result.FirstShortSegmentId);
        }

        [Test]
        public void LastReserve()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("Z", 10), new Segment("A", 20), new Segment("a", 30) }, 72, 2, 3, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Insufficient, result.Status);
            Assert.AreEqual(73L, result.RequiredMeters);
            Assert.AreEqual("a", result.FirstShortSegmentId);
        }

        [Test]
        public void EmptyReel()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("Z", 10), new Segment("A", 20), new Segment("a", 30) }, 0, 2, 3, 4);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Insufficient, result.Status);
            Assert.AreEqual(73L, result.RequiredMeters);
            Assert.AreEqual("Z", result.FirstShortSegmentId);
        }

        [Test]
        public void MaximumLength()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, long.MaxValue, long.MaxValue - 10, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Sufficient, result.Status);
            Assert.AreEqual(long.MaxValue, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void Overflow()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, 0, long.MaxValue, long.MaxValue, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void NegativeReel()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, -1, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void NegativeStart()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, 0, -1, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void NegativeEnd()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, 0, 0, -1, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void NegativeNode()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 10) }, 0, 0, 0, -1);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void MissingRoute()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                null, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void EmptyRoute()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new Segment[0], 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void DuplicateAfterShortage()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 1), new Segment("X", 2) }, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void BlankId()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment(" ", 1) }, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void ZeroLength()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", 0) }, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }

        [Test]
        public void NegativeLength()
        {
            var result = Evaluate(CargoFit.Feature.Pallets,
                new[] { new Segment("X", -1) }, 0, 0, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(null, result.RequiredMeters);
            Assert.AreEqual(null, result.FirstShortSegmentId);
        }
    }
}
