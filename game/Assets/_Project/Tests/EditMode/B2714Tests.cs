using Game.Gameplay;
using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.GrainVariance.Status;

namespace Game.Tests.EditMode
{
    public class B2714Tests
    {
        // WORKING_VALUE: synthetic weigh tickets and tolerance rules.
        [TestCase(10000L, 10100L, 100, Feature.LooseBulk, Status.Calculated, 100L, false)]
        [TestCase(10000L, 10101L, 100, Feature.LooseBulk, Status.Calculated, 101L, true)]
        [TestCase(10000L, 9899L, 100, Feature.LooseBulk, Status.Calculated, -101L, true)]
        [TestCase(199L, 198L, 100, Feature.LooseBulk, Status.Calculated, -1L, false)]
        [TestCase(199L, 197L, 100, Feature.LooseBulk, Status.Calculated, -2L, true)]
        [TestCase(1L, 1L, 0, Feature.LooseBulk, Status.Calculated, 0L, false)]
        [TestCase(long.MaxValue, 0L, 10000, Feature.LooseBulk, Status.Calculated, -long.MaxValue, false)]
        [TestCase(1L, long.MaxValue, 0, Feature.LooseBulk, Status.Calculated, long.MaxValue - 1, true)]
        [TestCase(0L, 1L, 0, Feature.LooseBulk, Status.InvalidInput, null, null)]
        [TestCase(1L, long.MinValue, 0, Feature.LooseBulk, Status.InvalidInput, null, null)]
        [TestCase(1L, 1L, -1, Feature.LooseBulk, Status.InvalidInput, null, null)]
        [TestCase(1L, 1L, 10001, Feature.LooseBulk, Status.InvalidInput, null, null)]
        [TestCase(10000L, 10101L, 100, null, Status.Unknown, null, null)]
        [TestCase(10000L, 10101L, 100, Feature.None, Status.Incompatible, null, null)]
        [TestCase(long.MinValue, 1L, 0, Feature.None, Status.Incompatible, null, null)]
        public void CompareTickets(long sent, long received, int tolerance, Feature? declared,
            Status expected, long? difference, bool? exceeds)
        {
            var result = GrainVariance.Compare(sent, received, tolerance, declared);
            Assert.That(result.State, Is.EqualTo(expected));
            Assert.That(result.DifferenceKg, Is.EqualTo(difference));
            Assert.That(result.ExceedsTolerance, Is.EqualTo(exceeds));
        }
    }
}
