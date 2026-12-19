using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.DomePickup;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE — synthetic minutes and module IDs.
    public class B6612Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void IndependentModulesUseLatestEndAcrossMidnight()
        {
            var modules = new[] { new Module("B", 2, 1), new Module("A", 10, 5) };
            var uses = new[] { new Use("A", 1438), new Use("B", 1445), new Use("A", 1400) };
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, modules, uses, 1453);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.Ready, result.State);
            Assert.AreEqual(1453L, result.Pickup.PickupMinute);
            Assert.AreEqual("A", result.Pickup.CriticalId);
            Assert.AreEqual(1448L, result.Pickup.ReadyMinutes["B"]);
            Assert.AreEqual(1453L, result.Pickup.ReadyMinutes["A"]);
            var again = Evaluate(Pallets, modules, uses);
            Assert.AreEqual(result.Pickup.PickupMinute, again.Pickup.PickupMinute);
            Assert.AreEqual(result.Pickup.CriticalId, again.Pickup.CriticalId);
            Assert.AreEqual("B", modules[0].Id);
            Assert.AreEqual(1438L, uses[0].EndMinute);
            Assert.AreEqual("B", uses[1].ModuleId);
            Assert.AreEqual(1400L, uses[2].EndMinute);
        }

        [Test]
        public void PackedModuleTiesByOrdinalInEitherOrder()
        {
            var packed = new Module("Z", 50, 20, 12);
            var active = new Module("a", 1, 1);
            var uses = new[] { new Use("a", 10) };
            foreach (var modules in new[] { new[] { active, packed }, new[] { packed, active } })
            {
                var plan = Evaluate(Pallets, modules, uses).Pickup;
                Assert.AreEqual(12L, plan.PickupMinute);
                Assert.AreEqual("Z", plan.CriticalId);
            }
        }

        [Test]
        public void AllPackedAtOrigin()
        {
            var plan = Evaluate(Pallets, new[] { new Module("A", 1, 2, 0) }, new Use[0], 0).Pickup;
            Assert.AreEqual(0L, plan.PickupMinute);
            Assert.AreEqual("A", plan.CriticalId);
        }

        [Test]
        public void LateCompletionIsInfeasible()
        {
            var result = Evaluate(Pallets, new[] { new Module("A", 2, 3) }, new[] { new Use("A", 5) }, 9);
            Assert.AreEqual(Status.Infeasible, result.State);
            Assert.IsNull(result.Pickup);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            void Blocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
            {
                var result = Evaluate(declared, null, null);
                Assert.AreEqual(expected, result.Fit);
                Assert.AreEqual(Status.Blocked, result.State);
                Assert.IsNull(result.Pickup);
            }
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        static void Invalid(Module[] modules, Use[] uses, long deadline = long.MaxValue)
        {
            var result = Evaluate(Pallets, modules, uses, deadline);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.Pickup);
        }

        [Test]
        public void RejectsMissingAndAmbiguousData()
        {
            var module = new Module("A", 0, 0);
            var modules = new[] { module };
            var uses = new[] { new Use("A", 0) };
            Invalid(null, uses);
            Invalid(modules, null);
            Invalid(new Module[0], new Use[0]);
            Invalid(new[] { module, module }, uses);
            Invalid(new[] { default(Module) }, uses);
            Invalid(new[] { new Module(" ", 0, 0, 0) }, new Use[0]);
            Invalid(modules, new Use[0]);
            Invalid(modules, new[] { default(Use) });
            Invalid(modules, new[] { uses[0], new Use("a", 0) });
            Invalid(new[] { new Module("A", 0, 0, 2) }, new[] { new Use("A", 3) });
        }

        [Test]
        public void RejectsNegativeMinutes()
        {
            var modules = new[] { new Module("A", 0, 0) };
            var uses = new[] { new Use("A", 0) };
            Invalid(modules, uses, -1);
            Invalid(modules, new[] { new Use("A", -1) });
            Invalid(new[] { new Module("A", -1, 0) }, uses);
            Invalid(new[] { new Module("A", 0, -1) }, uses);
            Invalid(new[] { new Module("A", 0, 0, -1) }, uses);
        }

        [Test]
        public void ChecksBothAdditionsWithoutRejectingMaximum()
        {
            var uses = new[] { new Use("A", long.MaxValue - 1) };
            Invalid(new[] { new Module("A", 2, 0) }, uses);
            Invalid(new[] { new Module("A", 1, 1) }, uses);
            var plan = Evaluate(Pallets, new[] { new Module("A", 1, 0) }, uses).Pickup;
            Assert.AreEqual(long.MaxValue, plan.PickupMinute);
        }
    }
}
