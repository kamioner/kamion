using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.NurseryBundles.Outcome;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2802Tests
    {
        // WORKING_VALUE
        private static readonly (string Id, long Size, long Available)[] stock =
            { ("B", 6, 4), ("C", 12, 1), ("A", 8, 3) };

        [Test]
        public void Boundary()
        {
            var result = NurseryBundles.Select(Feature.Pallets, 23, 1, stock);
            Assert.That(result, Is.EqualTo((Outcome.Success, "A", 3L, 1L)));
        }

        [Test]
        public void Over()
        {
            var result = NurseryBundles.Select(Feature.Pallets, 22, 1, stock);
            Assert.That(result, Is.EqualTo((Outcome.NoSolution, (string)null, 0L, 0L)));
        }

        [Test]
        public void Exact()
        {
            var result = NurseryBundles.Select(Feature.Pallets, 24, 0, stock);
            Assert.That(result, Is.EqualTo((Outcome.Success, "A", 3L, 0L)));
        }

        [Test]
        public void Invalid()
        {
            var result = NurseryBundles.Select(Feature.Pallets, 0, 1, stock);
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, (string)null, 0L, 0L)));
        }

        [Test]
        public void Unknown()
        {
            var result = NurseryBundles.Select(null, 0, -1, null);
            Assert.That(result, Is.EqualTo((Outcome.Unknown, (string)null, 0L, 0L)));
        }

        [Test]
        public void None()
        {
            var result = NurseryBundles.Select(Feature.None, 0, -1, null);
            Assert.That(result, Is.EqualTo((Outcome.Incompatible, (string)null, 0L, 0L)));
        }

        [Test]
        public void Tie()
        {
            var result = NurseryBundles.Select(Feature.Pallets, 21, 3, new[] { ("a", 7L, 3L), ("Z", 8L, 3L) });
            Assert.That(result, Is.EqualTo((Outcome.Success, "Z", 3L, 3L)));
        }

        [Test]
        public void Duplicate()
        {
            var result = NurseryBundles.Select(Feature.Pallets, 1, 0, new[] { ("A", 1L, 1L), ("A", 2L, 1L) });
            Assert.That(result, Is.EqualTo((Outcome.InvalidInput, (string)null, 0L, 0L)));
        }

        [Test]
        public void Limit()
        {
            var result = NurseryBundles.Select(Feature.Pallets, long.MaxValue, 1, new[] { ("L", 2L, long.MaxValue) });
            Assert.That(result, Is.EqualTo((Outcome.Success, "L", long.MaxValue / 2 + 1, 1L)));
        }

        [Test]
        public void Short()
        {
            var result = NurseryBundles.Select(Feature.Pallets, 23, 1, new[] { ("A", 8L, 2L), ("B", 7L, 1L) });
            Assert.That(result, Is.EqualTo((Outcome.NoSolution, (string)null, 0L, 0L)));
        }
    }
}
