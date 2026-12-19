using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryDoorBudget;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes and gameplay budgets.
    public class B8207Tests
    {
        const CargoFit.Feature Both = CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration;
        static readonly Batch Lot = new Batch("A", 0, 20, 6);
        static readonly Opening Left = new Opening("L", Door.Left, 2, 8);

        [Test]
        public void UnionClipsAtBothEndsAndCountsOverlapOnce()
        {
            var r = Evaluate(Both, new[] { Lot, new Batch("B", 7, 11, 4) },
                new[] { new Opening("R", Door.Right, 5, 12), Left,
                    new Opening("nested", Door.Left, 2, 3) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(Plan.Infeasible, r.Status);
            Assert.AreEqual(2, r.Results.Count);
            Assert.AreEqual(10L, r.Results[0].Minutes);
            Assert.AreEqual(8L, r.Results[0].ExhaustedAt);
            Assert.IsTrue(r.Results[0].Exceeded);
            Assert.AreEqual(4L, r.Results[1].Minutes);
            Assert.AreEqual(11L, r.Results[1].ExhaustedAt);
            Assert.IsFalse(r.Results[1].Exceeded);
        }

        [Test]
        public void ExactBudgetIsFeasible()
        {
            var r = Evaluate(Both, new[] { Lot }, new[] { Left, new Opening("R", Door.Right, 2, 8) });
            Assert.AreEqual(Plan.Feasible, r.Status);
            Assert.AreEqual(6L, r.Results[0].Minutes);
            Assert.AreEqual(8L, r.Results[0].ExhaustedAt);
            Assert.IsFalse(r.Results[0].Exceeded);
        }

        [Test]
        public void GapPreservesFirstExhaustionAndDoesNotConsumeMinutes()
        {
            var r = Evaluate(Both, new[] { Lot, new Batch("B", 0, 20, 8) },
                new[] { Left, new Opening("R", Door.Right, 15, 18) });
            Assert.AreEqual(9L, r.Results[0].Minutes);
            Assert.AreEqual(8L, r.Results[0].ExhaustedAt);
            Assert.AreEqual(17L, r.Results[1].ExhaustedAt);
        }

        [Test]
        public void TouchingStayAndZeroBudget()
        {
            var r = Evaluate(Both, new[] { new Batch("A", 0, 2, 1),
                new Batch("B", 8, 10, 0), new Batch("C", 7, 8, 0) }, new[] { Left });
            Assert.IsNull(r.Results[0].ExhaustedAt);
            Assert.AreEqual(0L, r.Results[2].Minutes);
            Assert.AreEqual(8L, r.Results[2].ExhaustedAt);
            Assert.IsFalse(r.Results[2].Exceeded);
            Assert.IsTrue(r.Results[1].Exceeded);
        }

        [Test]
        public void FitPrecedesValidation()
        {
            foreach (CargoFit.Feature? declared in new CargoFit.Feature?[] { null, (CargoFit.Feature)128,
                CargoFit.Feature.Pallets, CargoFit.Feature.Refrigeration, CargoFit.Feature.None })
            {
                var r = Evaluate(declared, null, null);
                Assert.AreEqual(declared == null || declared == (CargoFit.Feature)128
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible, r.Fit);
                Assert.IsNull(r.Status);
                Assert.IsNull(r.Results);
            }
        }

        [Test]
        public void InvalidDefinitionsReturnNoPartialResults()
        {
            var lots = new[] { Lot };
            var doors = new[] { Left };
            void Invalid(Batch[] batches, Opening[] openings)
            {
                var r = Evaluate(Both, batches, openings);
                Assert.AreEqual(Plan.InvalidData, r.Status);
                Assert.IsNull(r.Results);
            }
            Invalid(null, doors);
            Invalid(lots, null);
            Invalid(new Batch[0], doors);
            Invalid(new[] { Lot, Lot }, doors);
            Invalid(lots, new[] { Left, Left });
            Invalid(new[] { new Batch(" ", 0, 1, 0) }, doors);
            Invalid(new[] { new Batch("B", -1, 1, 0) }, doors);
            Invalid(new[] { new Batch("B", 2, 2, 0) }, doors);
            Invalid(new[] { new Batch("B", 1, 2, -1) }, doors);
            Invalid(lots, new[] { new Opening(null, Door.Left, 0, 1) });
            Invalid(lots, new[] { new Opening("x", (Door)5, 0, 1) });
            Invalid(lots, new[] { new Opening("x", Door.Left, -1, 1) });
            Invalid(lots, new[] { new Opening("x", Door.Left, 2, 1) });
        }

        [Test]
        public void MaximumMinuteDoesNotWrap()
        {
            var r = Evaluate(Both, new[] { new Batch("A", 1, long.MaxValue, long.MaxValue - 1) },
                new[] { new Opening("x", Door.Right, 0, long.MaxValue), Left });
            Assert.AreEqual(long.MaxValue - 1, r.Results[0].Minutes);
            Assert.AreEqual(long.MaxValue, r.Results[0].ExhaustedAt);
            Assert.AreEqual(Plan.Feasible, r.Status);
        }

        [Test]
        public void RepeatableOrdinalTiesAndUnchangedInputs()
        {
            var lots = new[] { new Batch("a", 1, 5, 9), new Batch("Z", 1, 5, 9), Lot };
            var doors = new[] { new Opening("R", Door.Right, 8, 10), Left };
            for (int i = 0; i < 2; i++)
            {
                var r = Evaluate(Both, lots, doors);
                Assert.AreEqual("A", r.Results[0].Id);
                Assert.AreEqual("Z", r.Results[1].Id);
                Assert.AreEqual("a", r.Results[2].Id);
                Assert.AreEqual(8L, r.Results[0].Minutes);
                Assert.AreEqual("a", lots[0].Id);
                Assert.AreEqual("R", doors[0].Id);
            }
            Assert.AreEqual(0L, Evaluate(Both, lots, new Opening[0]).Results[0].Minutes);
        }
    }
}
