using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.NurseryOrigin.Status;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2801Tests
    {
        // WORKING_VALUE
        private static readonly (string, string)[] Allowed = { ("oak", "N"), ("pine", "S") };
        private const Feature Pallets = Feature.Pallets;

        [Test]
        public void ExactPairsOnly()
        {
            Check(Pallets, Allowed, new[] {
                ("z", "oak", "N", 12L), ("x", "oak", "S", long.MaxValue),
                ("y", "pine", "N", 9L), ("A", "pine", "S", 30L)
            }, Status.Success, 42L, "A", "z");
        }

        [Test]
        public void SwappedOriginsHaveNoSolution()
        {
            Check(Pallets, Allowed, new[] {
                ("x", "oak", "S", 1L), ("y", "pine", "N", 2L)
            }, Status.NoSolution);
        }

        [Test]
        public void FitBeforeValidation()
        {
            Check(null, null, null, Status.Unknown);
            Check(Feature.None, null, null, Status.Incompatible);
            Check(Pallets, null, null, Status.InvalidInput);
        }

        [Test]
        public void RejectInvalidDataWithoutPartialResults()
        {
            Check(Pallets, Allowed, new[] { ("a", "oak", "N", 0L) }, Status.InvalidInput);
            Check(Pallets, Allowed, new[] {
                ("a", "oak", "N", 1L), ("a", "pine", "S", 2L)
            }, Status.InvalidInput);
            Check(Pallets, new[] { ("oak", " ") }, new[] { ("a", "oak", "N", 1L) }, Status.InvalidInput);
        }

        [Test]
        public void SumBoundary()
        {
            Check(Pallets, Allowed, new[] { ("a", "oak", "N", long.MaxValue) },
                Status.Success, long.MaxValue, "a");
            Check(Pallets, Allowed, new[] {
                ("a", "oak", "N", long.MaxValue), ("b", "pine", "S", 1L)
            }, Status.InvalidInput);
        }

        private static void Check(Feature? declared, (string, string)[] allowed,
            (string, string, string, long)[] batches, Status expected, long units = 0,
            params string[] ids)
        {
            var result = NurseryOrigin.Select(declared, allowed, batches);
            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.TotalUnits, Is.EqualTo(units));
            Assert.That(result.BatchIds, Is.EqualTo(ids));
        }
    }
}
