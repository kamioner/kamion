using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.NurseryWaterMass.Outcome;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B2806Tests
    {
        // WORKING_VALUE
        [Test]
        public void ChecksDeclarationAndWaterBalancePerPallet()
        {
            Verify(Outcome.Unknown, null, null, null, -1, -1, null);
            Verify(Outcome.Incompatible, null, null, Feature.None, -1, -1, null);
            Verify(Outcome.Fits, 1170, 30, Feature.Pallets, 1000, 1200, (200, 50), (30, 10));
            Verify(Outcome.Fits, 1170, 0, Feature.Pallets, 1000, 1170, (200, 50), (30, 10));
            Verify(Outcome.Overloaded, 1170, -70, Feature.Pallets, 1000, 1100, (200, 50), (30, 10));
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, 1000, 1200, (200, 50), (30, 31));
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, 1, 2, (1, -1));
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, 1, 2, (-1, 0));
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, -1, 2, (0, 0));
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, 1, -1, (0, 0));
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, 1, 2, null);
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, 1, 2);
            Verify(Outcome.InvalidInput, null, null, Feature.Pallets, long.MaxValue, long.MaxValue, (1, 0));
            Verify(Outcome.Fits, long.MaxValue, 0, Feature.Pallets, long.MaxValue, long.MaxValue, (long.MaxValue, long.MaxValue));
        }

        private static void Verify(Outcome status, long? total, long? margin, Feature? declared,
            long weighed, long limit, params (long, long)[] pallets)
        {
            var result = NurseryWaterMass.Check(declared, weighed, limit, pallets);
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.TotalGrams, Is.EqualTo(total));
            Assert.That(result.MarginGrams, Is.EqualTo(margin));
        }
    }
}
