using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DetourRacks;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic racks and panel masses in grams.
    public class B7005Tests
    {
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void FillsInOrderByGrossThenSlotsWithPartialLast()
        {
            var racks = new[] { new Rack("Z", 5, 1000, 7000), new Rack("A", 2, 500, 9000),
                new Rack("a", 3, 300, 9000) };
            var original = (Rack[])racks.Clone();
            var plan = Pack(Pallets | Feature.Refrigeration, 6, 2000, racks);
            Assert.AreEqual(Verdict.Compatible, plan.Fit);
            Assert.AreEqual(Outcome.Packed, plan.Status);
            Assert.AreEqual(3, plan.Loads.Count);
            CheckLoad(plan.Loads[0], "Z", 3, 6000, 7000);
            CheckLoad(plan.Loads[1], "A", 2, 4000, 4500);
            CheckLoad(plan.Loads[2], "a", 1, 2000, 2300);
            var repeat = Pack(Pallets | Feature.Refrigeration, 6, 2000, racks);
            Assert.AreEqual(plan.Status, repeat.Status);
            Assert.AreEqual(plan.Loads.Count, repeat.Loads.Count);
            for (int i = 0; i < racks.Length; i++)
            {
                Assert.AreEqual(original[i], racks[i]);
                Assert.AreEqual(plan.Loads[i], repeat.Loads[i]);
            }
        }

        static void CheckLoad(Load load, string id, int panels, long net, long gross)
        {
            Assert.AreEqual(id, load.RackId);
            Assert.AreEqual(panels, load.Panels);
            Assert.AreEqual(net, load.NetG);
            Assert.AreEqual(gross, load.GrossG);
        }

        [Test]
        public void OneGramTooHeavySkipsRackOrFailsWithoutPartialPlan()
        {
            var racks = new[] { new Rack("X", 2, 10, 109), new Rack("Y", 3, 10, 209) };
            var plan = Pack(Pallets, 1, 100, racks);
            Assert.AreEqual(1, plan.Loads.Count);
            CheckLoad(plan.Loads[0], "Y", 1, 100, 110);
            var failed = Pack(Pallets, 2, 100, racks);
            Assert.AreEqual(Outcome.Infeasible, failed.Status);
            Assert.IsNull(failed.Loads);
            Assert.AreEqual(Outcome.Infeasible, Pack(Pallets, 1, 100, new[] { racks[0] }).Status);
        }

        [Test]
        public void EmptyOrderNeedsNoRack()
        {
            var empty = new Rack[0];
            Assert.AreEqual(0, Pack(Pallets, 0, 1, empty).Loads.Count);
            Assert.AreEqual(Outcome.Infeasible, Pack(Pallets, 1, 1, empty).Status);
        }

        [Test]
        public void LimitsDoNotWrap()
        {
            var racks = new[] { new Rack("R", int.MaxValue, 1, long.MaxValue) };
            CheckLoad(Pack(Pallets, 1, long.MaxValue - 1, racks).Loads[0], "R", 1,
                long.MaxValue - 1, long.MaxValue);
            Assert.AreEqual(Outcome.Infeasible, Pack(Pallets, 1, long.MaxValue, racks).Status);
            Assert.AreEqual(int.MaxValue, Pack(Pallets, int.MaxValue, 1, racks).Loads[0].Panels);
        }

        [Test]
        public void ValidatesEvenUnusedDefinitions()
        {
            var good = new Rack("R", 1, 0, 1);
            foreach (var bad in new[] { good, new Rack("R", 2, 0, 2), new Rack(null, 1, 0, 1),
                new Rack(" ", 1, 0, 1), new Rack("S", 0, 0, 1), new Rack("S", 1, -1, 1),
                new Rack("S", 1, 0, 0), new Rack("S", 1, 2, 1) })
            {
                var result = Pack(Pallets, 1, 1, new[] { good, bad });
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Loads);
            }
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, 1, 1, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, -1, 1, new[] { good }).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Pallets, 1, 0, new[] { good }).Status);
        }

        [Test]
        public void CargoGatePrecedesOperation()
        {
            CheckBlocked(null, Verdict.Unknown);
            CheckBlocked((Feature)8, Verdict.Unknown);
            CheckBlocked(Feature.None, Verdict.Incompatible);
            CheckBlocked(Feature.LooseBulk, Verdict.Incompatible);
        }

        static void CheckBlocked(Feature? declared, Verdict expected)
        {
            var result = Pack(declared, 1, 1, new[] { new Rack("R", 1, 0, 1) });
            Assert.AreEqual(expected, result.Fit);
            Assert.IsNull(result.Status);
            Assert.IsNull(result.Loads);
        }
    }
}
