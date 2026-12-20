using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.VeloPartsRims;

namespace Game.Tests.EditMode
{
    public class B7207Tests
    {
        // WORKING_VALUE: first rim needs 130 mm and 1500 g including packaging.
        private const CargoFit.Feature Features = CargoFit.Feature.Pallets;
        private static Rim Standard => new Rim("R", 25, 7, 500);

        [TestCase(151, 4000, 9, 4, 3)]
        [TestCase(150, 4000, 9, 3, 3)]
        [TestCase(151, 2999, 7, 3, 3)]
        [TestCase(151, 3000, 1, 4, 1)]
        [TestCase(130, 4000, 2, 1, 2)]
        [TestCase(151, 1500, 2, 1, 2)]
        [TestCase(130, 1500, 1, 1, 1)]
        public void Fits(long height, long mass, long quantity, long capacity, long count)
        {
            var result = Calculate(Features, new[] { Standard }, "R", quantity,
                new Pallet(100, 5, 1000, height, mass));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Outcome.Ready, result.Status);
            Assert.AreEqual(capacity, result.Result.Value.Capacity);
            Assert.AreEqual(count, result.Result.Value.PalletCount);
        }

        [TestCase(129, 4000)]
        [TestCase(151, 1499)]
        [TestCase(1, 1)]
        public void CannotFitFirst(long height, long mass)
        {
            var result = Calculate(Features, new[] { Standard }, "R", 1,
                new Pallet(100, 5, 1000, height, mass));
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsFalse(result.Result.HasValue);
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void ChecksVehicleFirst(int flags, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = flags < 0 ? (CargoFit.Feature?)null : (CargoFit.Feature)flags;
            var result = Calculate(declared, null, null, 0, default);
            Assert.AreEqual(expected, result.Verdict);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsFalse(result.Result.HasValue);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var pallet = new Pallet(100, 5, 1000, 151, 4000);
            var rims = new[] { Standard };
            void Invalid(Rim[] catalog, string id, long amount, Pallet limits)
            {
                var result = Calculate(Features, catalog, id, amount, limits);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsFalse(result.Result.HasValue);
            }
            Invalid(null, "R", 1, pallet);
            Invalid(rims, "r", 1, pallet);
            Invalid(rims, null, 1, pallet);
            Invalid(rims, "R", 0, pallet);
            Invalid(rims, "R", -1, pallet);
            foreach (var bad in new[] { Standard, default, new Rim(" ", 1, 1, 1),
                new Rim(" R", 1, 1, 1), new Rim("B", 0, 1, 1),
                new Rim("B", 1, 0, 1), new Rim("B", 1, 1, -1) })
                Invalid(new[] { Standard, bad }, "R", 1, pallet);
            foreach (var bad in new[] { new Pallet(-1, 1, 1, 1, 1), new Pallet(1, -1, 1, 1, 1),
                new Pallet(1, 1, -1, 1, 1), new Pallet(1, 1, 1, 0, 1), new Pallet(1, 1, 1, 1, 0) })
                Invalid(rims, "R", 1, bad);
        }

        [Test]
        public void RepeatsWithoutReordering()
        {
            var rims = new[] { new Rim("r", 1, 1, 1), Standard };
            var pallet = new Pallet(100, 5, 1000, 151, 4000);
            var first = Calculate(Features | CargoFit.Feature.Refrigeration, rims, "R", 9, pallet);
            Assert.AreEqual(4L, first.Result.Value.Capacity);
            Assert.AreEqual(first, Calculate(Features | CargoFit.Feature.Refrigeration, rims, "R", 9, pallet));
            Assert.AreEqual("r", rims[0].Id);
            Assert.AreEqual(Standard, rims[1]);
        }

        [Test]
        public void HandlesLongLimits()
        {
            const long max = long.MaxValue;
            var rims = new[] { new Rim("R", 1, 1, 1) };
            var full = Calculate(Features, rims, "R", max, new Pallet(0, 0, 0, max, max));
            Assert.AreEqual(max, full.Result.Value.Capacity);
            Assert.AreEqual(1L, full.Result.Value.PalletCount);
            var pairs = Calculate(Features, rims, "R", max, new Pallet(0, 0, 0, 2, max));
            Assert.AreEqual(max / 2 + 1, pairs.Result.Value.PalletCount);
            var impossible = Calculate(Features, rims, "R", max, new Pallet(max, max, 0, 1, max));
            Assert.AreEqual(Outcome.Infeasible, impossible.Status);
        }
    }
}
