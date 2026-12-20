using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ArcheryTargetButtCut;

namespace Game.Tests.EditMode
{
    // B-10203. Fikcyjne dane scenariusza WORKING_VALUE, długości w mm.
    public class B10203Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CountsWholeStripsWithoutPoolingOffcuts()
        {
            var rolls = new[] { new Roll("b", 199), new Roll("A", 350, 20, 10),
                new Roll("C", 100, 1, 0) };
            var r = Calculate(Pallets, rolls, 100, 5, 6);
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.AreEqual(3, r.Cut.ByRoll.Count);
            Assert.AreEqual(("A", 3L), r.Cut.ByRoll[0]);
            Assert.AreEqual(("C", 0L), r.Cut.ByRoll[1]);
            Assert.AreEqual(("b", 1L), r.Cut.ByRoll[2]);
            Assert.AreEqual(4, r.Cut.Total);
            Assert.AreEqual(2, r.Cut.Shortage);
        }

        [Test]
        public void LastStripEndsAtEdge()
        {
            var r = Calculate(Pallets, new[] { new Roll("R", 320, 10) }, 100, 5, 3);
            Assert.AreEqual(Outcome.Fulfilled, r.Status);
            Assert.AreEqual(3, r.Cut.Total);
            Assert.AreEqual(0, r.Cut.Shortage);
            Assert.AreEqual(2, Calculate(Pallets, new[] { new Roll("R", 319, 10) },
                100, 5, 3).Cut.Total);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var r = Calculate(declared, null, 0, -1, -1);
                Assert.AreEqual(expected, r.Fit);
                Assert.AreEqual(Outcome.FitBlocked, r.Status);
                Assert.IsNull(r.Cut);
            }
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
        }

        [Test]
        public void InvalidInputNeverReturnsPartialCounts()
        {
            void Invalid(Roll[] rolls, long width = 1, long kerf = 0, long order = 1)
            {
                var r = Calculate(Pallets, rolls, width, kerf, order);
                Assert.AreEqual(Outcome.InvalidData, r.Status);
                Assert.IsNull(r.Cut);
            }
            var a = new Roll("A", 1);
            Invalid(null);
            Invalid(new[] { default(Roll) });
            Invalid(new[] { new Roll(" ", 1) });
            Invalid(new[] { a, a });
            Invalid(new[] { new Roll("A", 0) });
            Invalid(new[] { new Roll("A", 10, -1) });
            Invalid(new[] { new Roll("A", 10, 0, -1) });
            Invalid(new[] { new Roll("A", long.MaxValue, long.MaxValue, 1) });
            Invalid(new[] { a }, 0);
            Invalid(new[] { a }, kerf: -1);
            Invalid(new[] { a }, order: -1);
            Invalid(new[] { a, new Roll("B", long.MaxValue) });
        }

        [Test]
        public void ExtremeStepAndTotalRemainRepresentable()
        {
            var rolls = new[] { new Roll("A", long.MaxValue) };
            Assert.AreEqual(1, Calculate(Pallets, rolls, 1, long.MaxValue, 1).Cut.Total);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, rolls, 1, 0, 0).Cut.Total);
        }

        [Test]
        public void NoUsableMaterialIsValid()
        {
            var r = Calculate(Pallets, new[] { new Roll("A", 10, 4, 6) }, 2, 0, 1);
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.AreEqual(1, r.Cut.Shortage);
            Assert.AreEqual(Outcome.Fulfilled, Calculate(Pallets, new Roll[0], 1, 0, 0).Status);
        }

        [Test]
        public void RepeatableOrdinalOrderPreservesInputAndSurplus()
        {
            var rolls = new[] { new Roll("a", 10), new Roll("Z", 20) };
            var before = (Roll[])rolls.Clone();
            var first = Calculate(Pallets, rolls, 5, 0, 1);
            var second = Calculate(Pallets, rolls, 5, 0, 1);
            Assert.AreEqual(before, rolls);
            Assert.AreEqual(("Z", 4L), first.Cut.ByRoll[0]);
            Assert.AreEqual(6, first.Cut.Total);
            Assert.AreEqual(0, first.Cut.Shortage);
            Assert.AreEqual(first.Cut.ByRoll, second.Cut.ByRoll);
            Assert.AreEqual(first.Cut.Total, second.Cut.Total);
            Assert.AreEqual(first.Cut.Shortage, second.Cut.Shortage);
            Assert.AreEqual(first.Status, second.Status);
        }
    }
}
