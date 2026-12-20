using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CurlingSpareStones;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional turn across midnight.
    public class B10013Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MinimumCoversDeepestDeficit()
        {
            var events = new[] {
                new Entry("z", 1439, Kind.Withdrawal, 5),
                new Entry("a", 1439, Kind.Withdrawal, 2),
                new Entry("b", 1440, Kind.Withdrawal, 3),
                new Entry("c", 1440, Kind.Delivery, 2)
            };
            var result = Evaluate(Pallets, 3, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Plan.Value;
            Assert.IsFalse(plan.Feasible);
            Assert.AreEqual("z", plan.FirstShortage.Value.Id);
            Assert.AreEqual(1439L, plan.FirstShortage.Value.Minute);
            Assert.AreEqual(2L, plan.FirstMissing);
            Assert.AreEqual(5L, plan.AdditionalInitialStones);
            Assert.IsTrue(Evaluate(Pallets, 8, events).Plan.Value.Feasible);
            Assert.IsFalse(Evaluate(Pallets, 7, events).Plan.Value.Feasible);
            Assert.AreEqual(plan, Evaluate(Pallets, 3, events).Plan.Value);
            Assert.AreEqual("b", events[2].Id);
        }

        [Test]
        public void LateDeliveryCannotRepairEarlierShortage()
        {
            var plan = Evaluate(Pallets, 0, new[] {
                new Entry("late", 1441, Kind.Delivery, 9),
                new Entry("use", 1440, Kind.Withdrawal, 4)
            }).Plan.Value;
            Assert.AreEqual(1440L, plan.FirstShortage.Value.Minute);
            Assert.AreEqual(4L, plan.AdditionalInitialStones);
        }

        [Test]
        public void SameMinuteDeliveryPrecedesWithdrawal()
        {
            var plan = Evaluate(Pallets, 0, new[] {
                new Entry("A", 0, Kind.Withdrawal, 4),
                new Entry("a", 0, Kind.Delivery, 4)
            }).Plan.Value;
            Assert.IsNull(plan.FirstShortage);
            Assert.AreEqual(0L, plan.FirstMissing);
            Assert.AreEqual(0L, plan.AdditionalInitialStones);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Evaluate(null, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Evaluate(CargoFit.Feature.None, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void InvalidInputAndOverflowAreExplicit()
        {
            var e = new Entry("e", 0, Kind.Delivery, 1);
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, 0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, -1, new[] { e }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, new[] { e, e }));
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, new[] { default(Entry) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 0,
                new[] { new Entry("x", -1, Kind.Delivery, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 0,
                new[] { new Entry("x", 0, Kind.Withdrawal, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, 0,
                new[] { new Entry("x", 0, (Kind)99, 1) }));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, long.MaxValue, new[] { e }));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, 0, new[] {
                new Entry("x", 0, Kind.Withdrawal, long.MaxValue),
                new Entry("y", 1, Kind.Withdrawal, 1)
            }));
        }
    }
}
