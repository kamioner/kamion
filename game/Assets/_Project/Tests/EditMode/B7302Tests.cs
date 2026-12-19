using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetMats;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic dimensions in mm and stock in pieces.
    public class B7302Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(3000, 2000, 2000, 1000, 2L, true, 3, 1, 1L)]
        [TestCase(2000, 3000, 2000, 1000, 3L, false, 1, 3, 0L)]
        [TestCase(2001, 3000, 1000, 1000, 6L, false, 3, 3, 3L)]
        [TestCase(2000, 2000, 2000, 1000, 0L, false, 1, 2, 2L)]
        [TestCase(100, 200, 2000, 1000, long.MaxValue, false, 1, 1, 0L)]
        [TestCase(int.MaxValue, int.MaxValue, 1, 1, 0L, false, int.MaxValue, int.MaxValue, 4611686014132420609L)]
        [TestCase(int.MaxValue, 1, 2, 1, 0L, false, 1073741824, 1, 1073741824L)]
        public void CoversWithFewestWholeMats(int width, int length, int matWidth, int matLength,
            long stock, bool rotated, int columns, int rows, long shortage)
        {
            var result = PlanDelivery(Pallets | CargoFit.Feature.Refrigeration,
                width, length, matWidth, matLength, stock);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsTrue(result.Plan.HasValue);
            var layout = result.Plan.Value;
            Assert.AreEqual(rotated, layout.Rotated);
            Assert.AreEqual(columns, layout.Columns);
            Assert.AreEqual(rows, layout.Rows);
            Assert.AreEqual((long)columns * rows, layout.Required);
            Assert.AreEqual(shortage, layout.Shortage);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)9, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void BlockedCourseHasNoPlan(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = PlanDelivery(declared, 1000, 2000, 500, 500, 8);
            Assert.AreEqual(expected, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [TestCase(0, 1, 1, 1, 0L)]
        [TestCase(1, -1, 1, 1, 0L)]
        [TestCase(1, 1, 0, 1, 0L)]
        [TestCase(1, 1, 1, -1, 0L)]
        [TestCase(1, 1, 1, 1, long.MinValue)]
        public void RejectsInvalidData(int width, int length, int matWidth, int matLength, long stock)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PlanDelivery(Pallets, width, length, matWidth, matLength, stock));
        }

        [Test]
        public void RepeatingDeliveryGivesSameResult()
        {
            var first = PlanDelivery(Pallets, 3000, 2000, 2000, 1000, 3);
            Assert.IsTrue(first.Plan.HasValue);
            Assert.AreEqual(first, PlanDelivery(Pallets, 3000, 2000, 2000, 1000, 3));
        }
    }
}
