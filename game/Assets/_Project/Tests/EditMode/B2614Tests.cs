using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DairyRecovery;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B2614Tests
    {
        const CargoFit.Feature Full = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        static readonly string[] Kinds = { "milk" };
        static readonly Point Near = new Point("near", Kinds, 3, 1, 0, 150, 1);
        static readonly Point Wait = new Point("wait", Kinds, 4, 2, 120, 150, 1);
        static readonly Point Win = new Point("win", Kinds, 4, 8, 110, 150, 5);
        static readonly Point Other = new Point("other", new[] { "cream" }, 9, 0, 0, 150, 1);
        static readonly Point[] Points = { Near, Wait, Win, Other };

        static Outcome Run(params Point[] points) => Choose(Full, "milk", 4, 100, 140, points).Status;

        [Test]
        public void PreservesEquipmentVerdicts()
        {
            var unknown = Choose(null, "milk", 4, 100, 140, Points);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.IsNull(unknown.PointId);
            Assert.IsNull(unknown.FinishedAt);
            var missing = Choose(CargoFit.Feature.Pallets, "milk", 4, 100, 140, Points);
            Assert.AreEqual(Outcome.Incompatible, missing.Status);
            Assert.IsNull(missing.PointId);
            Assert.IsNull(missing.FinishedAt);
        }

        [Test]
        public void ChoosesEarliestCompletionIncludingWaitingAndService()
        {
            Assert.AreEqual(Outcome.NoSolution, Run(Near, Other));
            var result = Choose(Full, "milk", 4, 100, 140, Points);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("win", result.PointId);
            Assert.AreEqual(115L, result.FinishedAt);
        }

        [Test]
        public void BreaksTiesByOrdinalId()
        {
            var tie = new Point("Z", Kinds, 4, 10, 0, 150, 5);
            Assert.AreEqual("Z", Choose(Full, "milk", 4, 100, 140, new[] { Win, tie }).PointId);
        }

        [Test]
        public void EmptyAndExclusiveBoundariesGiveNoSolution()
        {
            Assert.AreEqual(Outcome.NoSolution, Run());
            Assert.AreEqual(Outcome.NoSolution, Run(new Point("x", Kinds, 4, 0, 110, 115, 5)));
            Assert.AreEqual(Outcome.NoSolution, Choose(Full, "milk", 4, 100, 115, new[] { Win }).Status);
        }

        [Test]
        public void RejectsInvalidDataEvenAfterFeasiblePoint()
        {
            Assert.AreEqual(Outcome.InvalidInput, Choose(Full, "milk", 0, 100, 140, Points).Status);
            Assert.AreEqual(Outcome.InvalidInput, Run(Win, Win));
            Assert.AreEqual(Outcome.InvalidInput, Run(Win, new Point("x", Kinds, 4, 0, 110, 110, 5)));
        }

        [Test]
        public void RejectsOverflowInEitherAddition()
        {
            Assert.AreEqual(Outcome.InvalidInput, Run(new Point("x", Kinds, 4, long.MaxValue, 0, 150, 5)));
            Assert.AreEqual(Outcome.InvalidInput, Run(new Point("x", Kinds, 4, 0, 0, 150, long.MaxValue)));
        }
    }
}
