using System;
using Game.Gameplay;
using NUnit.Framework;
using Pool = Game.Gameplay.CycleStageRadioPool;
using Shift = Game.Gameplay.CycleStageRadioPool.Shift;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic shifts and charging times in simulation minutes.
    public class B8909Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void OrdersTiesReleasesBothAndLeavesInputsIntact()
        {
            var radios = new[] { "R2", "R10" };
            var shifts = new[] {
                new Shift("D", 15, 20), new Shift("a", 0, 10),
                new Shift("Z", 0, 10), new Shift("C", 15, 19)
            };
            var result = Pool.Schedule(Pallets, radios, shifts, 5);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(4, result.Plan.Count);
            Assert.AreEqual("Z", result.Plan[0].Shift.Id);
            Assert.AreEqual("R10", result.Plan[0].RadioId);
            Assert.AreEqual("R2", result.Plan[1].RadioId);
            Assert.AreEqual("C", result.Plan[2].Shift.Id);
            Assert.AreEqual("R10", result.Plan[2].RadioId);
            Assert.AreEqual("R2", result.Plan[3].RadioId);
            Assert.AreEqual("R2", radios[0]);
            Assert.AreEqual("D", shifts[0].Id);
            var repeat = Pool.Schedule(Pallets, radios, shifts, 5);
            CollectionAssert.AreEqual(result.Plan, repeat.Plan);
        }

        [Test]
        public void SkipsOneMinuteEarlyAndReusesAtExactBoundaryAcrossMidnight()
        {
            var plan = Pool.Schedule(Pallets, new[] { "R" }, new[] {
                new Shift("A", 1430, 1439), new Shift("B", 1443, 1450),
                new Shift("C", 1444, 1446)
            }, 5).Plan;
            Assert.AreEqual(1444L, plan[0].ReadyMinute);
            Assert.IsTrue(plan[1].Skipped);
            Assert.IsNull(plan[1].ReadyMinute);
            Assert.AreEqual(1443L, plan[1].Shift.StartMinute);
            Assert.AreEqual(1450L, plan[1].Shift.EndMinute);
            Assert.AreEqual("R", plan[2].RadioId);
            Assert.AreEqual(1451L, plan[2].ReadyMinute);
        }

        [Test]
        public void ZeroChargeAllowsAdjacentShifts()
        {
            var plan = Pool.Schedule(Pallets, new[] { "R" }, new[] {
                new Shift("A", 0, 1), new Shift("B", 1, long.MaxValue)
            }, 0).Plan;
            Assert.AreEqual("R", plan[1].RadioId);
            Assert.AreEqual(long.MaxValue, plan[1].ReadyMinute);
        }

        [Test]
        public void EmptyPoolIsValid()
        {
            var result = Pool.Schedule(Pallets, Array.Empty<string>(), new[] { new Shift("A", 0, 1) }, 0);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Plan[0].Skipped);
        }

        [Test]
        public void ChecksTransportBeforeScheduling()
        {
            var unknown = Pool.Schedule(null, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Plan);
            var incompatible = Pool.Schedule(CargoFit.Feature.LooseBulk, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Plan);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndOverflow()
        {
            var r = new[] { "R" };
            var s = new[] { new Shift("A", 0, 1) };
            Assert.Throws<ArgumentNullException>(() => Pool.Schedule(Pallets, null, s, 0));
            Assert.Throws<ArgumentNullException>(() => Pool.Schedule(Pallets, r, null, 0));
            Assert.Throws<ArgumentException>(() => Pool.Schedule(Pallets, new[] { "R", "R" }, s, 0));
            Assert.Throws<ArgumentException>(() => Pool.Schedule(Pallets, new[] { " " }, s, 0));
            Assert.Throws<ArgumentException>(() => Pool.Schedule(Pallets, r, new[] { s[0], s[0] }, 0));
            Assert.Throws<ArgumentException>(() => Pool.Schedule(Pallets, r, new[] { new Shift(null, 0, 1) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pool.Schedule(Pallets, r, s, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pool.Schedule(Pallets, r, new[] { new Shift("A", -1, 1) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pool.Schedule(Pallets, r, new[] { new Shift("A", 1, 1) }, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pool.Schedule(Pallets, r, s, long.MaxValue));
        }
    }
}
