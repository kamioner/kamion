using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GelatoStacks;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample dimensions, masses, counts and IDs.
    public class B6203Tests
    {
        const F Both = F.Pallets | F.Refrigeration;

        static Result Sample(string[] ids, int count = 13, int height = 500, int gross = 900)
            => Pack(Both, ids, count, 4, 200, 100, 100, 100, height, gross);

        [Test]
        public void PartialTopUsesFullHeightAndActualMass()
        {
            var ids = new[] { "a", "Z", "b" };
            var r = Sample(ids);
            Assert.AreEqual(V.Compatible, r.Fit);
            Assert.AreEqual(Outcome.Packed, r.Status);
            Assert.AreEqual(2, r.FullLayersPerPallet);
            Assert.AreEqual(2, r.Loads.Count);
            Assert.AreEqual("Z", r.Loads[0].Id);
            Assert.AreEqual(8, r.Loads[0].Cartons);
            Assert.AreEqual(900, r.Loads[0].GrossG);
            Assert.AreEqual("a", r.Loads[1].Id);
            Assert.AreEqual(5, r.Loads[1].Cartons);
            Assert.AreEqual(2, r.Loads[1].Layers);
            Assert.AreEqual(500, r.Loads[1].HeightMm);
            Assert.AreEqual(600, r.Loads[1].GrossG);
            Assert.AreEqual("a", ids[0]);
            Assert.AreEqual("Z", ids[1]);
            Assert.AreEqual("b", ids[2]);
            var again = Sample(ids);
            Assert.AreEqual(r.Loads[0], again.Loads[0]);
            Assert.AreEqual(r.Loads[1], again.Loads[1]);
        }

        [TestCase(499, 900)]
        [TestCase(500, 899)]
        [TestCase(300, 500)]
        public void OneFullLayer(int height, int gross)
        {
            var r = Sample(new[] { "A", "B" }, 8, height, gross);
            Assert.AreEqual(1, r.FullLayersPerPallet);
            Assert.AreEqual(2, r.Loads.Count);
            Assert.AreEqual(4, r.Loads[1].Cartons);
            Assert.AreEqual(300, r.Loads[1].HeightMm);
            Assert.AreEqual(500, r.Loads[1].GrossG);
        }

        [TestCase(299, 900)]
        [TestCase(500, 499)]
        [TestCase(99, 99)]
        public void NoFullLayer(int height, int gross)
        {
            var r = Sample(new[] { "A" }, 1, height, gross);
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.AreEqual(0, r.FullLayersPerPallet);
            Assert.AreEqual(0, r.Loads.Count);
        }

        [Test]
        public void NoPartialPlanOnShortage()
        {
            var r = Sample(new[] { "A" }, 9);
            Assert.AreEqual(Outcome.Infeasible, r.Status);
            Assert.AreEqual(0, r.Loads.Count);
            Assert.AreEqual(Outcome.Infeasible, Sample(new string[0]).Status);
        }

        [Test]
        public void RejectInvalidInputs()
        {
            var ids = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Sample(null).Status);
            Assert.AreEqual(Outcome.InvalidData, Sample(new[] { "A", "A" }).Status);
            Assert.AreEqual(Outcome.InvalidData, Sample(new[] { " " }).Status);
            Assert.AreEqual(Outcome.InvalidData, Sample(new[] { " A" }).Status);
            Assert.AreEqual(Outcome.InvalidData, Sample(new string[] { null }).Status);
            Assert.AreEqual(Outcome.InvalidData, Sample(ids, 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Sample(ids, height: 0).Status);
            Assert.AreEqual(Outcome.InvalidData, Sample(ids, gross: -1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Both, ids, 1, 0, 1, 1, 0, 0, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Both, ids, 1, 1, 0, 1, 0, 0, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Both, ids, 1, 1, 1, 0, 0, 0, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Both, ids, 1, 1, 1, 1, -1, 0, 1, 1).Status);
            Assert.AreEqual(Outcome.InvalidData, Pack(Both, ids, 1, 1, 1, 1, 0, -1, 1, 1).Status);
        }

        [Test]
        public void ExtremeCountsDoNotWrap()
        {
            const int M = int.MaxValue;
            var ids = new[] { "A" };
            var r = Pack(Both, ids, M, M, M, 1, 0, 0, M, M);
            Assert.AreEqual(M, r.Loads[0].GrossG);
            Assert.AreEqual(M, r.Loads[0].HeightMm);
            Assert.AreEqual(Outcome.Infeasible, Pack(Both, ids, M, M, 1, M, 0, 0, M, M).Status);
            Assert.AreEqual(Outcome.Infeasible, Sample(ids, M).Status);
        }

        [TestCase(null, V.Unknown)]
        [TestCase((F)128, V.Unknown)]
        [TestCase(F.Pallets, V.Incompatible)]
        [TestCase(F.Refrigeration, V.Incompatible)]
        [TestCase(F.None, V.Incompatible)]
        public void CheckFitBeforeReadingManifest(F? declared, V expected)
        {
            var r = Pack(declared, null, 0, 0, 0, 0, 0, 0, 0, 0);
            Assert.AreEqual(expected, r.Fit);
            Assert.AreEqual(Outcome.Blocked, r.Status);
            Assert.AreEqual(0, r.Loads.Count);
        }
    }
}
