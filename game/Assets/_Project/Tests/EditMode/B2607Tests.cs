using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.DairyDoors;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // All fixtures are WORKING_VALUE.
    public class B2607Tests
    {
        private const CargoFit.Feature Full = Pallets | Refrigeration;
        private static readonly (long, long)[] Empty = new (long, long)[0];

        private static void Check(Outcome status, long? minutes, long? at,
            (Outcome Status, long? OpenMinutes, long? ExhaustedAt) result)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(minutes, result.OpenMinutes);
            Assert.AreEqual(at, result.ExhaustedAt);
        }

        [Test]
        public void NestedAndClipped()
        {
            var left = new[] { (130L, 160L), (90L, 115L) };
            var right = new[] { (103L, 110L), (140L, 155L), (80L, 100L), (150L, 170L) };
            Check(Outcome.Unknown, null, null, Evaluate(null, 100, 150, 25, left, right));
            Check(Outcome.Incompatible, null, null, Evaluate(Pallets, 100, 150, 25, left, right));
            Check(Outcome.Exceeded, 35, 140, Evaluate(Full, 100, 150, 25, left, right));
            Check(Outcome.Exceeded, 35, 115, Evaluate(Full, 100, 150, 15, left, right));
            Check(Outcome.WithinLimit, 35, 150, Evaluate(Full, 100, 150, 35, left, right));
            Check(Outcome.WithinLimit, 35, null, Evaluate(Full, 100, 150, 36, left, right));
        }

        [Test]
        public void Boundaries()
        {
            Check(Outcome.WithinLimit, 0, 10, Evaluate(Full, 10, 20, 0, Empty, Empty));
            Check(Outcome.Exceeded, 12, 9, Evaluate(Full, 1, 20, 7,
                new[] { (2L, 7L), (10L, 14L) }, new[] { (5L, 10L), (2L, 7L) }));
            Check(Outcome.WithinLimit, long.MaxValue, long.MaxValue,
                Evaluate(Full, 0, long.MaxValue, long.MaxValue,
                    new[] { (0L, 1L) }, new[] { (1L, long.MaxValue) }));
        }

        [Test]
        public void InvalidData()
        {
            Check(Outcome.InvalidInput, null, null, Evaluate(Full, -1, 2, 1, Empty, Empty));
            Check(Outcome.InvalidInput, null, null, Evaluate(Full, 2, 2, 1, Empty, Empty));
            Check(Outcome.InvalidInput, null, null, Evaluate(Full, 1, 2, -1, Empty, Empty));
            Check(Outcome.InvalidInput, null, null, Evaluate(Full, 1, 2, 1, null, Empty));
            Check(Outcome.InvalidInput, null, null, Evaluate(Full, 1, 2, 1, Empty, new[] { (7L, 4L) }));
            Check(Outcome.InvalidInput, null, null, Evaluate(Full, 1, 2, 1, new[] { (1L, 1L) }, Empty));
        }
    }
}
