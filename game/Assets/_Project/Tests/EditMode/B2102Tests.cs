using NUnit.Framework;
using static Game.Gameplay.DockTransferCutoff;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2102Tests
    {
        static void Check(long arrival, long departure, long unload, long transfer, long load,
            Feature? declared, Status state, long? slack = null, Phase phase = Phase.None)
        {
            var result = Evaluate(arrival, departure, unload, transfer, load, declared);
            Assert.That(result.State, Is.EqualTo(state));
            Assert.That(result.SlackMinutes, Is.EqualTo(slack));
            Assert.That(result.FirstLatePhase, Is.EqualTo(phase));
        }

        // WORKING_VALUE: synthetic minutes and declarations.
        [Test]
        public void DeadlinesAndMidnight()
        {
            Check(100, 115, 5, 5, 5, Feature.Pallets, Status.Calculated, 0);
            Check(100, 114, 5, 5, 5, Feature.Pallets, Status.Calculated, -1, Phase.Load);
            Check(1435, 1455, 5, 5, 5, Feature.Pallets, Status.Calculated, 5);
            Check(100, 110, 5, 5, 5, Feature.Pallets, Status.Calculated, -5, Phase.Load);
            Check(100, 105, 5, 5, 5, Feature.Pallets, Status.Calculated, -10, Phase.Transfer);
            Check(100, 104, 5, 5, 5, Feature.Pallets, Status.Calculated, -11, Phase.Unload);
            Check(100, 99, 5, 5, 5, Feature.Pallets, Status.Calculated, -16, Phase.Unload);
            Check(100, 100, 0, 0, 0, Feature.Pallets, Status.Calculated, 0);
        }

        [Test]
        public void Declarations()
        {
            Check(100, 115, 5, 5, 5, null, Status.Unknown);
            Check(100, 115, 5, 5, 5, Feature.None, Status.Incompatible);
            Check(100, 115, 5, 5, 5, (Feature)8, Status.Unknown);
        }

        [Test]
        public void NegativeMinutes()
        {
            Check(-1, 115, 5, 5, 5, Feature.Pallets, Status.InvalidInput);
            Check(100, -1, 5, 5, 5, Feature.Pallets, Status.InvalidInput);
            Check(100, 115, -1, 5, 5, Feature.Pallets, Status.InvalidInput);
            Check(100, 115, 5, -1, 5, Feature.Pallets, Status.InvalidInput);
            Check(100, 115, 5, 5, -1, Feature.Pallets, Status.InvalidInput);
        }

        [Test]
        public void ArithmeticLimits()
        {
            Check(long.MaxValue, 0, 1, 0, 0, Feature.Pallets, Status.Overflow);
            Check(long.MaxValue, 0, 0, 1, 0, Feature.Pallets, Status.Overflow);
            Check(long.MaxValue, 0, 0, 0, 1, Feature.Pallets, Status.Overflow);
            Check(long.MaxValue, 0, 0, 0, 0, Feature.Pallets, Status.Calculated, -long.MaxValue, Phase.Unload);
        }
    }
}
