using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Status = Game.Gameplay.QuarryHaulage.Status;

namespace Game.Tests.EditMode
{
    public class B2514Tests
    {
        // WORKING_VALUE: synthetic haulage inputs.
        [TestCase(12500, 1234, 100, Feature.LooseBulk, Status.Success, 15425L)]
        [TestCase(499, 1, 0, Feature.LooseBulk, Status.Success, 0L)]
        [TestCase(500, 1, 0, Feature.LooseBulk, Status.Success, 1L)]
        [TestCase(501, 1, 0, Feature.LooseBulk, Status.Success, 1L)]
        [TestCase(500, 1, 80, Feature.LooseBulk, Status.Success, 80L)]
        [TestCase(0, 1234, 80, Feature.LooseBulk, Status.Success, 0L)]
        [TestCase(1, 0, 80, Feature.LooseBulk, Status.Success, 80L)]
        [TestCase(1000, long.MaxValue, 0, Feature.LooseBulk, Status.Success, long.MaxValue)]
        [TestCase(1001, long.MaxValue, 0, Feature.LooseBulk, Status.NoSolution, null)]
        [TestCase(-1, 1, 0, Feature.LooseBulk, Status.InvalidInput, null)]
        [TestCase(1, -1, 0, Feature.LooseBulk, Status.InvalidInput, null)]
        [TestCase(1, 1, -1, Feature.LooseBulk, Status.InvalidInput, null)]
        [TestCase(0, 1, 80, null, Status.Unknown, null)]
        [TestCase(500, 1, 0, Feature.None, Status.Incompatible, null)]
        public void CalculateReturnsExpectedOutcomeAndAmount(int kg, long rate, long minimum,
            Feature? declared, Status expected, long? amount)
        {
            var result = QuarryHaulage.Calculate(kg, rate, minimum, declared);
            Assert.That(result.Outcome, Is.EqualTo(expected));
            Assert.That(result.AmountGrosze, Is.EqualTo(amount));
        }
    }
}
