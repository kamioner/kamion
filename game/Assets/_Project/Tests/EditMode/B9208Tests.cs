using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.CragResetDelay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional contract, absolute simulation minutes.
    public class B9208Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void SharedCrateUnblocksIndependentCrews()
        {
            var zones = new[] { new Zone("B", 1450, "x"), new Zone("A", 1435, "x", "y"),
                new Zone("C", 1445, "x") };
            var crates = new[] { "x", "y" };
            var before = Evaluate(Pallets, crates, zones, new[] { ("y", 1430L) });
            Assert.AreEqual(Outcome.Infeasible, before.Status);
            Assert.AreEqual(3, before.Missing.Count);
            Assert.AreEqual(0, before.Starts.Count);

            var after = Evaluate(Pallets, crates, zones, new[] { ("y", 1430L), ("x", 1445L) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, after.Verdict);
            Assert.AreEqual(Outcome.Complete, after.Status);
            Assert.AreEqual(0, after.Missing.Count);
            Assert.AreEqual(3, after.Starts.Count);
            Assert.AreEqual(("A", 10L, "x"), after.Starts[0]);
            Assert.AreEqual(("B", 0L, "x"), after.Starts[1]);
            Assert.AreEqual(("C", 0L, "x"), after.Starts[2]);
        }

        [Test]
        public void MissingCratesDoNotBlockOtherZones()
        {
            var result = Evaluate(Pallets, new[] { "x", "Z", "a" },
                new[] { new Zone("z", 0, "a", "Z"), new Zone("A", 0, "x"),
                    new Zone("b", 1, "x", "a") }, new[] { ("x", long.MaxValue) });
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.AreEqual(1, result.Starts.Count);
            Assert.AreEqual(("A", long.MaxValue, "x"), result.Starts[0]);
            Assert.AreEqual(2, result.Missing.Count);
            Assert.AreEqual("b", result.Missing[0].ZoneId);
            Assert.AreEqual("z", result.Missing[1].ZoneId);
            Assert.AreEqual("Z", result.Missing[1].CrateIds[0]);
            Assert.AreEqual("a", result.Missing[1].CrateIds[1]);
        }

        [Test]
        public void OrdinalTieIsRepeatableWithoutReorderingInput()
        {
            var ids = new[] { "a", "Z" };
            var zones = new[] { new Zone("S", 0, ids) };
            var events = new[] { ("a", 5L), ("Z", 5L) };
            var first = Evaluate(Pallets, ids, zones, events);
            Assert.AreEqual(("S", 5L, "Z"), first.Starts[0]);
            Assert.AreEqual(first.Starts[0], Evaluate(Pallets, ids, zones, events).Starts[0]);
            Assert.AreEqual("a", ids[0]);
            Assert.AreEqual(("a", 5L), events[0]);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = Evaluate(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(Outcome.NoPlan, unknown.Status);
            Assert.IsNull(unknown.Starts);
            Assert.IsNull(unknown.Missing);
            var rejected = Evaluate(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Verdict);
            Assert.AreEqual(Outcome.NoPlan, rejected.Status);
            Assert.IsNull(rejected.Starts);
            Assert.IsNull(rejected.Missing);
        }

        [Test]
        public void InvalidDefinitionsReferencesAndMinutesRejectEntirePlan()
        {
            var ids = new[] { "x" };
            var zone = new Zone("S", 0, "x");
            var zones = new[] { zone };
            var events = new[] { ("x", 0L) };
            const Outcome bad = Outcome.InvalidData;
            Assert.AreEqual(bad, Evaluate(Pallets, null, zones, events).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, new[] { "x", "x" }, zones, events).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, new[] { zone, zone }, events).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, new[] { new Zone(" ", 0) }, events).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, new[] { new Zone("S", -1) }, events).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, new[] { new Zone("S", 0, "y") }, events).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, new[] { new Zone("S", 0, "x", "x") }, events).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, zones, new[] { ("x", -1L) }).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, zones, new[] { ("y", 0L) }).Status);
            Assert.AreEqual(bad, Evaluate(Pallets, ids, zones, new[] { ("x", 0L), ("x", 1L) }).Status);
        }
    }
}
