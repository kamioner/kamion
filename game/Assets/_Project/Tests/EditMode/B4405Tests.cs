using NUnit.Framework;
using Game.Gameplay;
using D = Game.Gameplay.CeramicLayers.Definition;
using O = Game.Gameplay.CeramicLayers.Outcome;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic cartons and pallet limits.
    public class B4405Tests
    {
        static D Sample(string id = "A", long gross = 1250, long height = 350) =>
            new D(id, 4, 100, 100, 200, 50, gross, height);

        [TestCase(17, 1250, 350, 10, 2, 7, 1, 3)]
        [TestCase(20, 1250, 350, 10, 2, 10, 2, 2)]
        [TestCase(16, 2000, 250, 8, 2, 8, 2, 0)]
        [TestCase(3, 300, 150, 1, 3, 1, 0, 1)]
        public void Layout(int count, int gross, int height, int capacity, int pallets,
            int last, int full, int partial)
        {
            var r = CeramicLayers.Plan(F.Pallets | F.Refrigeration, count, Sample("A", gross, height));
            Assert.AreEqual(CargoFit.Verdict.Compatible, r.Fit);
            Assert.AreEqual(O.Planned, r.Status);
            Assert.AreEqual(capacity, r.Capacity);
            Assert.AreEqual(pallets, r.Pallets);
            Assert.AreEqual(last, r.LastCartons);
            Assert.AreEqual(full, r.LastFullLayers);
            Assert.AreEqual(partial, r.LastPartialCartons);
        }

        [Test]
        public void GatePrecedesValidation()
        {
            var unknown = CeramicLayers.Plan(null, -1, null);
            var incompatible = CeramicLayers.Plan(F.None, -1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(O.Skipped, unknown.Status);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(O.Skipped, incompatible.Status);
        }

        [TestCase(299, 350)]
        [TestCase(1250, 149)]
        [TestCase(100, 40)]
        public void NoRoom(int gross, int height)
        {
            Assert.AreEqual(O.NoFit, CeramicLayers.Plan(F.Pallets, 1, Sample("A", gross, height)).Status);
        }

        [Test]
        public void RejectsInvalidInput()
        {
            Assert.AreEqual(O.InvalidData, CeramicLayers.Plan(F.Pallets, 0, Sample()).Status);
            Assert.AreEqual(O.InvalidData, CeramicLayers.Plan(F.Pallets, 1).Status);
            Assert.AreEqual(O.InvalidData, CeramicLayers.Plan(F.Pallets, 1, null).Status);
            Assert.AreEqual(O.InvalidData, CeramicLayers.Plan(F.Pallets, 1, Sample(), Sample("A", 500)).Status);
            foreach (var d in new[] { Sample(" "), Sample(null), Sample("A", 0), Sample("A", 500, -1),
                new D("A", 0, 1, 1, 1, 1, 2, 2), new D("A", 1, 0, 1, 1, 1, 2, 2),
                new D("A", 1, 1, 0, 1, 1, 2, 2), new D("A", 1, 1, 1, -1, 1, 2, 2),
                new D("A", 1, 1, 1, 1, -1, 2, 2) })
                Assert.AreEqual(O.InvalidData, CeramicLayers.Plan(F.Pallets, 1, d).Status);
        }

        [Test]
        public void StableChoice()
        {
            var options = new[] { Sample("a"), Sample("Z"), Sample("B", 300) };
            Assert.AreEqual("Z", CeramicLayers.Plan(F.Pallets, 17, options).Id);
            Assert.AreEqual("a", options[0].Id);
            Assert.AreEqual("Z", CeramicLayers.Plan(F.Pallets, 17, options[2], options[1], options[0]).Id);
        }

        [Test]
        public void LargeCounts()
        {
            const long m = long.MaxValue;
            var r = CeramicLayers.Plan(F.Pallets, m, new D("A", m, 1, 1, 0, 0, m, m));
            Assert.AreEqual(m, r.Capacity);
            Assert.AreEqual(1, r.Pallets);
            Assert.AreEqual(m, r.LastCartons);
            Assert.AreEqual(m, CeramicLayers.Plan(F.Pallets, m, Sample("A", 300)).Pallets);
        }
    }
}
