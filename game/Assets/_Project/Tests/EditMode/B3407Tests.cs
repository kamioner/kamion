using NUnit.Framework;
using Game.Gameplay;
using D = Game.Gameplay.GritScaleTicket.Decision;
using F = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B3407Tests
    {
        // WORKING_VALUE: all sample weights are in kg.
        [TestCase(1000, 3000, 2000, 100, 3200, D.Ready, 2000, 1900, 2100, 0)]
        [TestCase(1000, 2800, 2000, 100, 3200, D.Add, 1800, 1900, 2100, 100)]
        [TestCase(1000, 3200, 2000, 100, 3500, D.Remove, 2200, 1900, 2100, -100)]
        [TestCase(1000, 3051, 2000, 100, 3050, D.Remove, 2051, 1900, 2050, -1)]
        [TestCase(1000, 2900, 2000, 100, 2900, D.Ready, 1900, 1900, 1900, 0)]
        [TestCase(1000, 1000, 50, 100, 1100, D.Ready, 0, 0, 100, 0)]
        [TestCase(0, 0, int.MaxValue, 0, int.MaxValue, D.Add, 0, int.MaxValue, int.MaxValue, int.MaxValue)]
        [TestCase(0, int.MaxValue, int.MaxValue, int.MaxValue, 0, D.Remove, int.MaxValue, 0, 0, -int.MaxValue)]
        public void MinimumCorrection(int tare, int gross, int target, int tolerance, int limit,
            D status, int net, int min, int max, int change)
        {
            var result = GritScaleTicket.Evaluate("W1", F.LooseBulk, tare, gross, target, tolerance, limit);
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.NetKg, Is.EqualTo(net));
            Assert.That(result.MinNetKg, Is.EqualTo(min));
            Assert.That(result.MaxNetKg, Is.EqualTo(max));
            Assert.That(result.AdjustmentKg, Is.EqualTo(change));
        }

        [TestCase("W1", F.LooseBulk, 1000, 3000, 2000, 100, 2899, D.NoSolution, 2000)]
        [TestCase("W1", F.LooseBulk, 1000, 1000, 0, 0, 999, D.NoSolution, 0)]
        [TestCase("W1", F.LooseBulk, 1000, 999, 0, 0, 2000, D.InvalidInput, null)]
        [TestCase("W1", F.LooseBulk, -1, 0, 0, 0, 0, D.InvalidInput, null)]
        [TestCase("W1", F.LooseBulk, 0, -1, 0, 0, 0, D.InvalidInput, null)]
        [TestCase("W1", F.LooseBulk, 0, 0, -1, 0, 0, D.InvalidInput, null)]
        [TestCase("W1", F.LooseBulk, 0, 0, 0, -1, 0, D.InvalidInput, null)]
        [TestCase("W1", F.LooseBulk, 0, 0, 0, 0, -1, D.InvalidInput, null)]
        [TestCase(" ", F.LooseBulk, 0, 0, 0, 0, 0, D.InvalidInput, null)]
        [TestCase(null, F.LooseBulk, 0, 0, 0, 0, 0, D.InvalidInput, null)]
        [TestCase("W1", null, 0, 0, 0, 0, 0, D.Unknown, null)]
        [TestCase("W1", (F)12, 0, 0, 0, 0, 0, D.Unknown, null)]
        [TestCase("W1", F.None, 0, 0, 0, 0, 0, D.Incompatible, null)]
        public void NoPlan(string id, F? declared, int tare, int gross, int target, int tolerance,
            int limit, D status, int? net)
        {
            var result = GritScaleTicket.Evaluate(id, declared, tare, gross, target, tolerance, limit);
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.NetKg, Is.EqualTo(net));
            Assert.That(result.MinNetKg, Is.Null);
            Assert.That(result.MaxNetKg, Is.Null);
            Assert.That(result.AdjustmentKg, Is.Null);
        }
    }
}
