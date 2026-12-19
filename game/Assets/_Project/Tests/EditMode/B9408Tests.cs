using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LetterpressPressUnload;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B9408Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Variant Bay(string id, long minutes, params (long, long)[] windows)
            => new Variant { Id = id, CapacityG = 500000, PassageMm = 900,
                ServiceMinutes = minutes, Windows = windows };

        private static Result Run(params Variant[] variants)
            => Choose(Pallets, 480000, 20000, 900, 1438, variants);

        [Test]
        public void EarliestFinishAcrossMidnightIsRepeatable()
        {
            var bays = new[] { Bay("a", 7, (1430, 1450)), Bay("Z", 5, (1500, 1520), (1440, 1445)),
                Bay("B", 9, (1400, 1500)) };
            var result = Run(bays);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Cargo);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(("Z", 1440L, 1445L), result.Plan.Value);
            Assert.AreEqual(0, result.Rejected.Count);
            Assert.AreEqual(result.Plan, Run(bays).Plan);
            Assert.AreEqual(result.Plan, Run(bays[1], bays[0], bays[2]).Plan);
            Assert.AreEqual("a", bays[0].Id);
            Assert.AreEqual(1500L, bays[1].Windows[0].From);
        }

        [Test]
        public void PalletExceedsCapacityByOneGram()
        {
            var bay = Bay("P", 5, (1400, 1443));
            Assert.AreEqual(("P", 1438L, 1443L), Run(bay).Plan.Value);
            bay.CapacityG = 499999;
            var result = Run(bay);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
            Assert.AreEqual(Reason.OverCapacity, result.Rejected["P"]);
        }

        [Test]
        public void AdjacentWindowsCannotBeJoined()
        {
            var bay = Bay("N", 5, (1400, 1440), (1440, 1444));
            bay.PassageMm = 899;
            var result = Run(bay, Bay("Y", 1, (1438, 1439)));
            Assert.AreEqual(Reason.NoWindow | Reason.TooNarrow, result.Rejected["N"]);
            Assert.AreEqual(("Y", 1438L, 1439L), result.Plan.Value);
            Assert.AreEqual(Outcome.Infeasible, Run().Status);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Choose(null, 0, 0, 0, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Cargo);
            Assert.AreEqual(Outcome.CargoBlocked, unknown.Status);
            Assert.IsFalse(unknown.Plan.HasValue);
            var missing = Choose(CargoFit.Feature.None, 0, 0, 0, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Cargo);
            Assert.AreEqual(Outcome.CargoBlocked, missing.Status);
            Assert.IsFalse(missing.Plan.HasValue);
        }

        [Test]
        public void InvalidDefinitionsDiscardPartialPlans()
        {
            var bay = Bay("A", 1, (1438, 1450));
            var duplicate = Run(bay, Bay("A", 2, (1440, 1450)));
            Assert.AreEqual(Outcome.InvalidData, duplicate.Status);
            Assert.IsFalse(duplicate.Plan.HasValue);
            Assert.AreEqual(Outcome.InvalidData, Run(bay, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Bay(" ", 1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Bay("A", 0)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Bay("A", 1, (2, 2))).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(Bay("A", 1, null)).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Pallets, long.MaxValue, 1, 1, 0, new[] { bay }).Status);
        }

        [Test]
        public void TimeCannotWrap()
        {
            var bays = new[] { Bay("A", 2, (0, long.MaxValue)) };
            var late = Choose(Pallets, 1, 1, 1, long.MaxValue - 1, bays);
            Assert.AreEqual(Reason.NoWindow, late.Rejected["A"]);
            Assert.AreEqual(long.MaxValue, Choose(Pallets, 1, 1, 1, long.MaxValue - 2, bays).Plan.Value.Finish);
        }
    }
}
