using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.CrateNestHeight.Status;

namespace Game.Tests.EditMode
{
    public class B1904Tests
    {
        // WORKING_VALUE
        [TestCase(null, 100, 200, 50, 400, 9, S.Unknown, 0, null)]
        [TestCase(F.None, 100, 200, 50, 400, 9, S.Incompatible, 0, null)]
        [TestCase(F.Pallets, 100, 200, 50, 400, 9, S.Fits, 3, 0)]
        [TestCase(F.Pallets, 100, 200, 50, 400, 2, S.Fits, 2, 50)]
        [TestCase(F.Pallets, 100, 200, 50, 100, 9, S.Fits, 0, 0)]
        [TestCase(F.Pallets, 100, 200, 50, 99, 9, S.NoRoomForBase, 0, null)]
        [TestCase(F.Pallets, 100, 200, 50, 299, 9, S.Fits, 0, 199)]
        [TestCase(F.Pallets, 100, 200, 50, 300, 9, S.Fits, 1, 0)]
        [TestCase(F.Pallets, 100, 200, 50, 400, 0, S.Fits, 0, 300)]
        [TestCase(F.Pallets | F.Refrigeration, 100, 200, 50, 399, 9, S.Fits, 2, 49)]
        [TestCase((F)9, 0, 1, 1, 10, 1, S.Unknown, 0, null)]
        [TestCase(F.None, 0, 0, 0, 0, 0, S.Incompatible, 0, null)]
        [TestCase(F.Pallets, -1, 1, 1, 1, 1, S.InvalidInput, 0, null)]
        [TestCase(F.Pallets, 0, 0, 1, 1, 1, S.InvalidInput, 0, null)]
        [TestCase(F.Pallets, 0, 1, 0, 1, 1, S.InvalidInput, 0, null)]
        [TestCase(F.Pallets, 0, 1, -1, 1, 1, S.InvalidInput, 0, null)]
        [TestCase(F.Pallets, 0, 1, 1, -1, 1, S.InvalidInput, 0, null)]
        [TestCase(F.Pallets, 0, 1, 1, 1, -1, S.InvalidInput, 0, null)]
        [TestCase(F.Pallets, 0, 1, 1, int.MaxValue, int.MaxValue, S.Fits, int.MaxValue, 0)]
        [TestCase(F.Pallets, int.MaxValue, int.MaxValue, 1, int.MaxValue, 1, S.Fits, 0, 0)]
        [TestCase(F.Pallets, 0, 1, int.MaxValue, int.MaxValue, int.MaxValue, S.Fits, 1, int.MaxValue - 1)]
        public void CalculatesCapacityAndClearance(F? declared, int baseMm, int firstMm,
            int incrementMm, int heightLimitMm, int countLimit, S state, int count, int? clearanceMm)
        {
            var result = CrateNestHeight.Calculate(declared, baseMm, firstMm,
                incrementMm, heightLimitMm, countLimit);

            Assert.That(result.State, Is.EqualTo(state));
            Assert.That(result.Count, Is.EqualTo(count));
            Assert.That(result.ClearanceMm, Is.EqualTo(clearanceMm));
        }
    }
}
