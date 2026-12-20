using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.QuarryPileSurvey;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic survey dimensions and inventory.
    public class B3509Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static readonly Sector A = new Sector("A", 0, 0, 10, 10, 5);

        [Test]
        public void TwoHalvesMakeOneWithoutReordering()
        {
            var sectors = new[] { new Sector("B", 10, 0, 10, 10, 5), A };
            var r = Measure(Bulk, sectors, 1000, 2);
            Assert.AreEqual(Outcome.Success, r.Status);
            Assert.AreEqual(1000L, r.VolumeCm3);
            Assert.AreEqual(1L, r.MassKg);
            Assert.AreEqual(-1L, r.DeviationKg);
            Assert.AreEqual("B", sectors[0].Id);
            Assert.AreEqual("A", sectors[1].Id);
        }

        [Test]
        public void FloorsOnlyFinalMass()
        {
            var b = new Sector("a", 0, -20, 10, 20, 5);
            var r = Measure(Bulk | CargoFit.Feature.Pallets, new[] { A, b }, 1999, 1);
            Assert.AreEqual(1500L, r.VolumeCm3);
            Assert.AreEqual(2L, r.MassKg);
            Assert.AreEqual(1L, r.DeviationKg);
            Assert.AreEqual(0L, Measure(Bulk, new[] { A }, 1000, 0).MassKg);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Measure(null, null, 0, -1);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.IsNull(unknown.MassKg);
            var blocked = Measure(CargoFit.Feature.None, new[] { A }, 1000, 1);
            Assert.AreEqual(Outcome.Incompatible, blocked.Status);
            Assert.IsNull(blocked.VolumeCm3);
            Assert.IsNull(blocked.DeviationKg);
        }

        [Test]
        public void MissingSurveyDiffersFromInvalidInput()
        {
            Assert.AreEqual(Outcome.NoMeasurement, Measure(Bulk, new Sector[0], 1, 0).Status);
            Assert.AreEqual(Outcome.InvalidInput, Measure(Bulk, null, 1, 0).Status);
            Assert.AreEqual(Outcome.InvalidInput, Measure(Bulk, new[] { A }, 0, 0).Status);
            Assert.AreEqual(Outcome.InvalidInput, Measure(Bulk, new[] { A }, -1, 0).Status);
            Assert.AreEqual(Outcome.InvalidInput, Measure(Bulk, new[] { A }, 1, -1).Status);
        }

        [Test]
        public void RejectsBadGeometryAndIds()
        {
            foreach (var b in new[] {
                new Sector("B", 9, 9, 1, 1, 1),
                new Sector("A", 10, 0, 1, 1, 1),
                new Sector(" ", 10, 0, 1, 1, 1),
                new Sector("B", 10, 0, 0, 1, 1),
                new Sector("B", 10, 0, 1, -1, 1),
                new Sector("B", 10, 0, 1, 1, 0) })
            {
                Assert.AreEqual(Outcome.InvalidInput, Measure(Bulk, new[] { A, b }, 1, 0).Status);
            }
        }

        [Test]
        public void ChecksIndividualAndTotalVolume()
        {
            const int m = int.MaxValue;
            var a = new Sector("A", 0, 0, m, m, 2);
            var b = new Sector("B", m, 0, m, m, 1);
            var c = new Sector("C", 0, 0, m, m, 3);
            Assert.AreEqual(Outcome.InvalidInput, Measure(Bulk, new[] { a, b }, 1, 0).Status);
            Assert.AreEqual(Outcome.InvalidInput, Measure(Bulk, new[] { c }, 1, 0).Status);
        }

        [Test]
        public void AllowsWideProductButRejectsUnrepresentableMass()
        {
            var cube = new Sector("C", 0, 0, 100, 100, 100);
            Assert.AreEqual(long.MaxValue, Measure(Bulk, new[] { cube }, long.MaxValue, 0).MassKg);
            var extra = new Sector("D", 100, 0, 1, 1, 1);
            var r = Measure(Bulk, new[] { cube, extra }, long.MaxValue, 0);
            Assert.AreEqual(Outcome.InvalidInput, r.Status);
            Assert.IsNull(r.MassKg);
        }
    }
}
