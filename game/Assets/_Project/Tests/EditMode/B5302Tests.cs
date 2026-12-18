using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LoomGate;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions and clearances in mm.
    public class B5302Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Opening Entry = new Opening("Z", 1200, 1530);
        static readonly Opening Door = new Opening("A", 840, 1530);

        [Test]
        public void TurnBeforeEntryAndExactContact()
        {
            var route = new[] { Entry, Door };
            var plan = Check(Pallets | CargoFit.Feature.Refrigeration, 1200, 800, 1500, 20, 30, true, route);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Status);
            Assert.AreEqual(2, plan.Results.Count);
            Assert.AreEqual(Orientation.Original, plan.Results[0].Position);
            Assert.AreEqual("Z", plan.Results[0].FirstObstacleId);
            Assert.AreEqual(Orientation.QuarterTurn, plan.Results[1].Position);
            Assert.IsTrue(plan.Results[1].Fits);
            Assert.IsNull(plan.Results[1].FirstObstacleId);
        }

        [Test]
        public void ForbiddenTurnLeavesNoFeasiblePosition()
        {
            var plan = Check(Pallets, 1200, 800, 1500, 20, 30, false, new[] { Door });
            Assert.AreEqual(1, plan.Results.Count);
            Assert.IsFalse(plan.Results[0].Fits);
            Assert.AreEqual("A", plan.Results[0].FirstObstacleId);
        }

        [Test]
        public void FirstObstaclesFollowRouteAndRepeatWithoutMutation()
        {
            var route = new[] { Entry, new Opening("B", 839, 1530), new Opening("A", 1, 1) };
            for (int i = 0; i < 2; i++)
            {
                var results = Check(Pallets, 1200, 800, 1500, 20, 30, true, route).Results;
                Assert.AreEqual("Z", results[0].FirstObstacleId);
                Assert.AreEqual("B", results[1].FirstObstacleId);
                Assert.AreEqual(Entry, route[0]);
                Assert.AreEqual(new Opening("B", 839, 1530), route[1]);
                Assert.AreEqual(new Opening("A", 1, 1), route[2]);
            }
        }

        [Test]
        public void OneMillimetreTooLowBlocksBoth()
        {
            var results = Check(Pallets, 800, 700, 1500, 20, 31, true, new[] { Door }).Results;
            Assert.AreEqual("A", results[0].FirstObstacleId);
            Assert.AreEqual("A", results[1].FirstObstacleId);
        }

        [Test]
        public void BothFitWithZeroMarginsAndOrdinalIds()
        {
            var route = new[] { Door, new Opening("a", 840, 1530) };
            var results = Check(Pallets, 840, 800, 1530, 0, 0, true, route).Results;
            Assert.IsTrue(results[0].Fits);
            Assert.IsTrue(results[1].Fits);
        }

        [Test]
        public void LargeMarginsNeverWrap()
        {
            const int max = int.MaxValue;
            var route = new[] { new Opening("M", max, max) };
            Assert.IsFalse(Check(Pallets, max, 1, 1, max, 0, false, route).Results[0].Fits);
            Assert.IsFalse(Check(Pallets, 1, 1, max, 0, max, false, route).Results[0].Fits);
            Assert.IsTrue(Check(Pallets, max, 1, max, 0, 0, false, route).Results[0].Fits);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Check(null, 0, 0, 0, 0, 0, false, null);
            var flags = Check((CargoFit.Feature)9, 0, 0, 0, 0, 0, false, null);
            var incompatible = Check(CargoFit.Feature.None, 0, 0, 0, 0, 0, false, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Results);
            Assert.AreEqual(CargoFit.Verdict.Unknown, flags.Status);
            Assert.IsNull(flags.Results);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Results);
        }

        [Test]
        public void InvalidLoadOrClearance()
        {
            var route = new[] { Door };
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 0, 1, 1, 0, 0, true, route));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, -1, 1, 0, 0, false, route));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 1, 0, 0, 0, true, route));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 1, 1, -1, 0, true, route));
            Assert.Throws<ArgumentOutOfRangeException>(() => Check(Pallets, 1, 1, 1, 0, -1, true, route));
        }

        [Test]
        public void InvalidRouteEvenAfterBlockage()
        {
            void Validate(params Opening[] route) => Check(Pallets, 2000, 2000, 1, 0, 0, true, route);
            Assert.Throws<ArgumentNullException>(() => Validate(null));
            Assert.Throws<ArgumentException>(() => Validate());
            Assert.Throws<ArgumentException>(() => Validate(Door, Door));
            Assert.Throws<ArgumentException>(() => Validate(Door, new Opening(" ", 1, 1)));
            Assert.Throws<ArgumentException>(() => Validate(default(Opening)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(new Opening("X", 0, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => Validate(new Opening("X", 1, -1)));
        }
    }
}
