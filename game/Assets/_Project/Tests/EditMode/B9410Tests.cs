using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.LetterpressTypeReuse;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic batches and absolute minutes.
    public class B9410Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void BreakdownCreatesOverlapAndFirstPeakWins()
        {
            var batches = new[]
            {
                new Batch("z", "a", 9, 1, 5, 0),
                new Batch("b", "Z", 5, 1445, 1450, 0),
                new Batch("c", "Z", 3, 1438, 1440, 3),
                new Batch("d", "Z", 2, 1441, 1444, 0)
            };
            var original = (Batch[])batches.Clone();
            var result = Calculate(Pallets, batches);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Cargo);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(2, result.Peaks.Count);
            Assert.AreEqual("Z", result.Peaks[0].Symbol);
            Assert.AreEqual(5L, result.Peaks[0].Count);
            Assert.AreEqual(1441L, result.Peaks[0].FirstMinute);
            Assert.AreEqual("a", result.Peaks[1].Symbol);
            Assert.AreEqual(9L, result.Peaks[1].Count);
            Assert.AreEqual(1L, result.Peaks[1].FirstMinute);
            CollectionAssert.AreEqual(original, batches);
            CollectionAssert.AreEqual(result.Peaks, Calculate(Pallets, batches).Peaks);
        }

        [Test]
        public void ReturnAndPickupShareMinute()
        {
            var result = Calculate(Pallets, new[]
            {
                new Batch("next", "A", long.MaxValue, 12, 14, 0),
                new Batch("first", "A", 4, 6, 10, 2)
            });
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(long.MaxValue, result.Peaks[0].Count);
            Assert.AreEqual(12L, result.Peaks[0].FirstMinute);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            var missing = Calculate(null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Cargo);
            Assert.AreEqual(Outcome.CargoUnknown, missing.Status);
            Assert.AreEqual(0, missing.Peaks.Count);
            var rejected = Calculate(CargoFit.Feature.None, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Cargo);
            Assert.AreEqual(Outcome.Incompatible, rejected.Status);
            Assert.AreEqual(0, rejected.Peaks.Count);
        }

        [Test]
        public void InvalidDefinitionsAndWindows()
        {
            Invalid(null);
            Invalid(default(Batch));
            Invalid(new Batch("x", " ", 1, 0, 1, 0));
            Invalid(new Batch("x", "A", 0, 0, 1, 0));
            Invalid(new Batch("x", "A", 1, -1, 1, 0));
            Invalid(new Batch("x", "A", 1, 1, 1, 0));
            Invalid(new Batch("x", "A", 1, 0, 1, -1));
            Invalid(new Batch("x", "A", 1, 0, 1, 0), new Batch("x", "B", 1, 1, 2, 0));
        }

        [Test]
        public void OverflowDiscardsWholePlan()
        {
            Invalid(new Batch("x", "A", 1, 0, long.MaxValue, 1));
            Invalid(new Batch("x", "A", long.MaxValue, 0, 4, 0),
                new Batch("y", "A", 1, 1, 3, 0));
            Invalid(new Batch("x", "A", long.MaxValue, 0, 4, 0),
                new Batch("y", "A", 1, 0, 3, 0));
        }

        [Test]
        public void EmptyScheduleNeedsNoType()
        {
            var result = Calculate(Pallets, System.Array.Empty<Batch>());
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(0, result.Peaks.Count);
        }

        private static void Invalid(params Batch[] batches)
        {
            var result = Calculate(Pallets, batches);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.AreEqual(0, result.Peaks.Count);
        }
    }
}
