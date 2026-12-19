using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using Delay = Game.Gameplay.LibraryRunDelay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Leg = Game.Gameplay.LibraryRunDelay.Leg;
using Outcome = Game.Gameplay.LibraryRunDelay.StopOutcome;
using Reason = Game.Gameplay.LibraryRunDelay.SkipReason;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public sealed class B8607Tests
    {
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void TypicalRouteWaitsServesAndSkipsInOrder()
        {
            var legs = new[]
            {
                new Leg("F01", 15.0, 510.0, 560.0, 20.0),
                new Leg("F02", 25.5, 540.0, 570.0, 14.5),
                new Leg("F03", 10.0, 500.0, 580.0, 5.0),
                new Leg("F04", 12.0, 580.0, 620.0, 18.0)
            };

            var (verdict, plan) = Delay.Evaluate(Pallets, 480.0, legs);

            Assert.AreEqual(Verdict.Compatible, verdict);
            Assert.IsNotNull(plan);
            Assert.AreEqual(480.0, plan.DepartureMinute);
            Assert.AreEqual(610.0, plan.EndMinute);
            Assert.AreEqual(62.5, plan.TotalTravelMinutes);
            Assert.AreEqual(15.0, plan.TotalWaitMinutes);
            Assert.AreEqual(52.5, plan.TotalServiceMinutes);
            Assert.IsFalse(plan.AllServed);
            Assert.AreEqual(new[] { "F01", "F02", "F04" }, plan.ServedBranchIds.ToArray());
            Assert.AreEqual(new[] { "F03" }, plan.SkippedBranchIds.ToArray());
            Assert.AreEqual(4, plan.Stops.Count);

            var s0 = plan.Stops[0];
            Assert.AreEqual("F01", s0.BranchId);
            Assert.AreEqual(Outcome.Served, s0.Outcome);
            Assert.AreEqual(Reason.None, s0.SkipReason);
            Assert.AreEqual(495.0, s0.ArrivalMinute);
            Assert.AreEqual(15.0, s0.WaitMinutes);
            Assert.AreEqual(510.0, s0.ServiceStartMinute);
            Assert.AreEqual(530.0, s0.ServiceEndMinute);
            Assert.AreEqual(530.0, s0.DepartureMinute);

            var s1 = plan.Stops[1];
            Assert.AreEqual("F02", s1.BranchId);
            Assert.AreEqual(Outcome.Served, s1.Outcome);
            Assert.AreEqual(555.5, s1.ArrivalMinute);
            Assert.AreEqual(0.0, s1.WaitMinutes);
            Assert.AreEqual(555.5, s1.ServiceStartMinute);
            Assert.AreEqual(570.0, s1.ServiceEndMinute);
            Assert.AreEqual(570.0, s1.DepartureMinute);

            var s2 = plan.Stops[2];
            Assert.AreEqual("F03", s2.BranchId);
            Assert.AreEqual(Outcome.Skipped, s2.Outcome);
            Assert.AreEqual(Reason.ArrivedAtOrAfterClose, s2.SkipReason);
            Assert.AreEqual(580.0, s2.ArrivalMinute);
            Assert.AreEqual(0.0, s2.WaitMinutes);
            Assert.IsNull(s2.ServiceStartMinute);
            Assert.IsNull(s2.ServiceEndMinute);
            Assert.AreEqual(580.0, s2.DepartureMinute);

            var s3 = plan.Stops[3];
            Assert.AreEqual("F04", s3.BranchId);
            Assert.AreEqual(Outcome.Served, s3.Outcome);
            Assert.AreEqual(592.0, s3.ArrivalMinute);
            Assert.AreEqual(0.0, s3.WaitMinutes);
            Assert.AreEqual(592.0, s3.ServiceStartMinute);
            Assert.AreEqual(610.0, s3.ServiceEndMinute);
            Assert.AreEqual(610.0, s3.DepartureMinute);
        }

        [Test]
        public void BoundarySkipFirstBranchAllowsServingNext()
        {
            var legs = new[]
            {
                new Leg("B01", 20.0, 10.0, 50.0, 40.0),
                new Leg("B02", 15.0, 20.0, 60.0, 20.0)
            };

            var (verdict, plan) = Delay.Evaluate(Pallets, 0.0, legs);

            Assert.AreEqual(Verdict.Compatible, verdict);
            Assert.AreEqual(new[] { "B01" }, plan.SkippedBranchIds.ToArray());
            Assert.AreEqual(new[] { "B02" }, plan.ServedBranchIds.ToArray());
            Assert.AreEqual(Outcome.Skipped, plan.Stops[0].Outcome);
            Assert.AreEqual(Reason.ServiceExceedsWindow, plan.Stops[0].SkipReason);
            Assert.AreEqual(20.0, plan.Stops[0].ArrivalMinute);
            Assert.AreEqual(20.0, plan.Stops[0].DepartureMinute);
            Assert.AreEqual(0.0, plan.Stops[0].WaitMinutes);

            Assert.AreEqual(Outcome.Served, plan.Stops[1].Outcome);
            Assert.AreEqual(35.0, plan.Stops[1].ArrivalMinute);
            Assert.AreEqual(35.0, plan.Stops[1].ServiceStartMinute);
            Assert.AreEqual(55.0, plan.Stops[1].ServiceEndMinute);
            Assert.AreEqual(55.0, plan.EndMinute);

            // Early arrival at an impossible window skips immediately without waiting for open.
            var earlyImpossible = new[]
            {
                new Leg("E01", 10.0, 30.0, 50.0, 25.0),
                new Leg("E02", 15.0, 20.0, 45.0, 20.0)
            };
            var second = Delay.Evaluate(Pallets, 0.0, earlyImpossible).Plan;
            Assert.AreEqual(new[] { "E01" }, second.SkippedBranchIds.ToArray());
            Assert.AreEqual(new[] { "E02" }, second.ServedBranchIds.ToArray());
            Assert.AreEqual(0.0, second.TotalWaitMinutes);
            Assert.AreEqual(10.0, second.Stops[0].DepartureMinute);
            Assert.AreEqual(25.0, second.Stops[1].ArrivalMinute);
            Assert.AreEqual(45.0, second.Stops[1].ServiceEndMinute);
        }

        [Test]
        public void ServiceEndingAtCloseIsAllowedAndArrivalAtCloseIsSkipped()
        {
            var legs = new[]
            {
                new Leg("W01", 10.0, 10.0, 30.0, 20.0),
                new Leg("W02", 0.0, 10.0, 30.0, 0.0),
                new Leg("W03", 5.0, 40.0, 50.0, 0.0)
            };

            var plan = Delay.Evaluate(Pallets, 0.0, legs).Plan;

            Assert.AreEqual(Outcome.Served, plan.Stops[0].Outcome);
            Assert.AreEqual(30.0, plan.Stops[0].ServiceEndMinute);
            Assert.AreEqual(Outcome.Skipped, plan.Stops[1].Outcome);
            Assert.AreEqual(Reason.ArrivedAtOrAfterClose, plan.Stops[1].SkipReason);
            Assert.AreEqual(Outcome.Served, plan.Stops[2].Outcome);
            Assert.AreEqual(5.0, plan.Stops[2].WaitMinutes);
            Assert.AreEqual(40.0, plan.Stops[2].ServiceStartMinute);
            Assert.AreEqual(40.0, plan.Stops[2].ServiceEndMinute);
            Assert.AreEqual(40.0, plan.EndMinute);
        }

        [Test]
        public void EmptyRouteReturnsDepartureState()
        {
            var (verdict, plan) = Delay.Evaluate(Pallets, 120.5, Array.Empty<Leg>());

            Assert.AreEqual(Verdict.Compatible, verdict);
            Assert.IsNotNull(plan);
            Assert.AreEqual(120.5, plan.DepartureMinute);
            Assert.AreEqual(120.5, plan.EndMinute);
            Assert.AreEqual(0.0, plan.TotalTravelMinutes);
            Assert.AreEqual(0.0, plan.TotalWaitMinutes);
            Assert.AreEqual(0.0, plan.TotalServiceMinutes);
            Assert.IsTrue(plan.AllServed);
            Assert.AreEqual(0, plan.Stops.Count);
            Assert.AreEqual(0, plan.ServedBranchIds.Count);
            Assert.AreEqual(0, plan.SkippedBranchIds.Count);
        }

        [Test]
        public void CargoGateVerdictsReturnNoPlan()
        {
            var unknownNull = Delay.Evaluate(null, -1.0, null);
            Assert.AreEqual(Verdict.Unknown, unknownNull.Verdict);
            Assert.IsNull(unknownNull.Plan);

            var unknownFlag = Delay.Evaluate((Feature)8, double.NaN, null);
            Assert.AreEqual(Verdict.Unknown, unknownFlag.Verdict);
            Assert.IsNull(unknownFlag.Plan);

            var incompatibleNone = Delay.Evaluate(Feature.None, -1.0, null);
            Assert.AreEqual(Verdict.Incompatible, incompatibleNone.Verdict);
            Assert.IsNull(incompatibleNone.Plan);

            var incompatibleOther = Delay.Evaluate(Feature.Refrigeration, 0.0, Array.Empty<Leg>());
            Assert.AreEqual(Verdict.Incompatible, incompatibleOther.Verdict);
            Assert.IsNull(incompatibleOther.Plan);

            var compatibleCombined = Delay.Evaluate(Feature.Pallets | Feature.Refrigeration, 0.0, Array.Empty<Leg>());
            Assert.AreEqual(Verdict.Compatible, compatibleCombined.Verdict);
            Assert.IsNotNull(compatibleCombined.Plan);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var empty = Array.Empty<Leg>();
            Assert.Throws<ArgumentNullException>(() => Delay.Evaluate(Pallets, 0.0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, -0.1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, double.NaN, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, double.PositiveInfinity, empty));
            Assert.Throws<ArgumentException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg(null, 1, 0, 10, 1) }));
            Assert.Throws<ArgumentException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("   ", 1, 0, 10, 1) }));
            Assert.Throws<ArgumentException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg(" A", 1, 0, 10, 1) }));
            Assert.Throws<ArgumentException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", 1, 0, 10, 1), new Leg("A", 1, 0, 10, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", -1, 0, 10, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", double.NaN, 0, 10, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", 1, -1, 10, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", 1, 0, double.PositiveInfinity, 1) }));
            Assert.Throws<ArgumentException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", 1, 10, 10, 1) }));
            Assert.Throws<ArgumentException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", 1, 12, 10, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("A", 1, 0, 10, -1) }));

            // Case-sensitive ordinal IDs are distinct.
            var caseDistinct = Delay.Evaluate(Pallets, 0.0, new[]
            {
                new Leg("A", 1, 0, 10, 1),
                new Leg("a", 1, 0, 10, 1)
            });
            Assert.AreEqual(Verdict.Compatible, caseDistinct.Verdict);
            Assert.AreEqual(2, caseDistinct.Plan.ServedBranchIds.Count);
        }

        [Test]
        public void RejectsTimeOverflow()
        {
            Assert.Throws<OverflowException>(() => Delay.Evaluate(Pallets, double.MaxValue,
                new[] { new Leg("O1", double.MaxValue, 0, double.MaxValue, 0) }));
            Assert.Throws<OverflowException>(() => Delay.Evaluate(Pallets, 0.0,
                new[] { new Leg("O2", 0.0, double.MaxValue * 0.6, double.MaxValue, double.MaxValue * 0.6) }));
            Assert.Throws<OverflowException>(() => Delay.Evaluate(Pallets, 0.0,
                new[]
                {
                    new Leg("O3", double.MaxValue * 0.6, 0, double.MaxValue, 0),
                    new Leg("O4", double.MaxValue * 0.6, 0, double.MaxValue, 0)
                }));
        }

        [Test]
        public void RepeatableWithoutMutatingInputs()
        {
            var legs = new[]
            {
                new Leg("R1", 15.0, 510.0, 560.0, 20.0),
                new Leg("R2", 25.5, 540.0, 570.0, 14.5),
                new Leg("R3", 10.0, 500.0, 580.0, 5.0)
            };
            var original = (Leg[])legs.Clone();

            var first = Delay.Evaluate(Pallets, 480.0, legs);
            var second = Delay.Evaluate(Pallets, 480.0, legs);

            Assert.AreEqual(first.Verdict, second.Verdict);
            Assert.AreEqual(first.Plan.EndMinute, second.Plan.EndMinute);
            Assert.AreEqual(first.Plan.TotalTravelMinutes, second.Plan.TotalTravelMinutes);
            Assert.AreEqual(first.Plan.TotalWaitMinutes, second.Plan.TotalWaitMinutes);
            Assert.AreEqual(first.Plan.TotalServiceMinutes, second.Plan.TotalServiceMinutes);
            Assert.AreEqual(first.Plan.ServedBranchIds.ToArray(), second.Plan.ServedBranchIds.ToArray());
            Assert.AreEqual(first.Plan.SkippedBranchIds.ToArray(), second.Plan.SkippedBranchIds.ToArray());
            Assert.IsTrue(first.Plan.Stops.SequenceEqual(second.Plan.Stops));
            Assert.AreEqual(original, legs);
        }
    }
}
