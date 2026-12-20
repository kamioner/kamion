using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CableReelCutOrder;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: wszystkie długości próbne w metrach.
    public class B3602Tests
    {
        private static void Check(Result result, Outcome status, int? remaining, params string[] ids)
        {
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(remaining, result.RemainingMeters);
            CollectionAssert.AreEqual(ids, result.CompletedIds);
        }

        [Test]
        public void ExactFinalSegmentNeedsNoAllowance()
        {
            var order = new[] { new Segment("z", 6), new Segment("a", 3) };
            Check(Evaluate(Pallets, 10, 1, order), Outcome.Completed, 0, "z", "a");
            Assert.AreEqual("z", order[0].Id);
            Assert.AreEqual(3, order[1].Meters);
        }

        [Test]
        public void ChargesAllowanceEvenOnLastPartialCut()
        {
            Check(Evaluate(Pallets, 10, 2, new[] { new Segment("a", 3) }), Outcome.Completed, 5, "a");
        }

        [Test]
        public void StopsBeforeUnaffordableAllowanceWithoutSkipping()
        {
            var order = new[] { new Segment("z", 3), new Segment("b", 4), new Segment("a", 1) };
            Check(Evaluate(Pallets, 10, 2, order), Outcome.InsufficientCable, 5, "z");
        }

        [Test]
        public void EmptyReelCannotSupplyFirstSegment()
        {
            Check(Evaluate(Pallets, 0, 0, new[] { new Segment("a", 1) }), Outcome.InsufficientCable, 0);
        }

        [Test]
        public void LargeAllowanceCannotWrap()
        {
            Check(Evaluate(Pallets, int.MaxValue, int.MaxValue, new[] { new Segment("a", 1) }),
                Outcome.InsufficientCable, int.MaxValue);
        }

        [Test]
        public void OrdinalIdsAndZeroAllowance()
        {
            Check(Evaluate(Pallets, 3, 0, new[] { new Segment("a", 1), new Segment("A", 1) }),
                Outcome.Completed, 1, "a", "A");
        }

        [Test]
        public void RejectsInvalidOrderBeforeCutting()
        {
            var one = new Segment("a", 1);
            Check(Evaluate(Pallets, -1, 0, new[] { one }), Outcome.InvalidData, null);
            Check(Evaluate(Pallets, 1, -1, new[] { one }), Outcome.InvalidData, null);
            Check(Evaluate(Pallets, 1, 0, null), Outcome.InvalidData, null);
            Check(Evaluate(Pallets, 1, 0, new Segment[0]), Outcome.InvalidData, null);
            Check(Evaluate(Pallets, 1, 0, new[] { one, one }), Outcome.InvalidData, null);
            Check(Evaluate(Pallets, 1, 0, new[] { new Segment(" ", 1) }), Outcome.InvalidData, null);
            Check(Evaluate(Pallets, 1, 0, new[] { new Segment("a", 0) }), Outcome.InvalidData, null);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            var result = Evaluate(null, -1, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(null, result.RemainingMeters);
            Assert.AreEqual(0, result.CompletedIds.Count);
        }

        [Test]
        public void IncompatibleSkipsCutting()
        {
            var result = Evaluate(None, 1, 0, new[] { new Segment("a", 1) });
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.AreEqual(null, result.RemainingMeters);
            Assert.AreEqual(0, result.CompletedIds.Count);
        }
    }
}
