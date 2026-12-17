using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Outcome = Game.Gameplay.DairyReserve.Outcome;

namespace Game.Tests.EditMode
{
    public class B2610Tests
    {
        private const Feature Full = Feature.Pallets | Feature.Refrigeration;

        // WORKING_VALUE
        [TestCase(null, 0, 0, 0, 0, Outcome.Unknown, 0L, 0L)]
        [TestCase(Feature.Pallets, 1000, 200, 500, 600, Outcome.Incompatible, 0L, 0L)]
        [TestCase(Full, 1000, 200, 500, 600, Outcome.Success, 30L, 0L)]
        [TestCase(Full, 999, 200, 500, 600, Outcome.Success, 29L, 0L)]
        [TestCase(Full, 700, 200, 500, 600, Outcome.Success, 0L, 0L)]
        [TestCase(Full, 699, 200, 500, 600, Outcome.Deficit, 0L, 1L)]
        [TestCase(Full, -1, 0, 0, 1, Outcome.InvalidInput, 0L, 0L)]
        [TestCase(Full, 0, -1, 0, 1, Outcome.InvalidInput, 0L, 0L)]
        [TestCase(Full, 0, 0, -1, 1, Outcome.InvalidInput, 0L, 0L)]
        [TestCase(Full, 0, 0, 0, 0, Outcome.InvalidInput, 0L, 0L)]
        [TestCase(Full, 0, 0, 0, -1, Outcome.InvalidInput, 0L, 0L)]
        [TestCase(Full, int.MaxValue, 0, 0, 1, Outcome.Success, 128849018820L, 0L)]
        [TestCase(Full, 0, int.MaxValue, int.MaxValue, 1, Outcome.Deficit, 0L, 4294967294L)]
        [TestCase(null, 1000, 200, 500, 600, Outcome.Unknown, 0L, 0L)]
        [TestCase((Feature)8, 1000, 200, 500, 600, Outcome.Unknown, 0L, 0L)]
        public void CalculatesReserve(Feature? declared, int availableWh, int reserveWh,
            int onwardWh, int idlePowerW, Outcome status, long minutes, long deficitWh)
        {
            var result = DairyReserve.Calculate(declared, availableWh, reserveWh, onwardWh, idlePowerW);
            Assert.That(result, Is.EqualTo((status, minutes, deficitWh)));
        }
    }
}
