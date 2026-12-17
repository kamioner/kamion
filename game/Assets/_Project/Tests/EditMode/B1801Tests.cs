using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using C = Game.Gameplay.BulkPayloadLimit.Constraint;

namespace Game.Tests.EditMode
{
    public class B1801Tests
    {
        // WORKING_VALUE
        [TestCase(null, 3, 666, 10, 8, V.Unknown, null, C.None)]
        [TestCase(F.None, 3, 666, 10, 8, V.Incompatible, null, C.None)]
        [TestCase(F.LooseBulk, 3, 666, 10, 8, V.Compatible, 1, C.Volume)]
        [TestCase(F.LooseBulk, 3, 666, 10, 9, V.Compatible, 1, C.Both)]
        [TestCase(F.LooseBulk, 3, 666, 10, 11, V.Compatible, 0, C.TareOverLimit)]
        [TestCase(F.LooseBulk, 4, 750, 10, 8, V.Compatible, 2, C.GrossMass)]
        [TestCase(F.LooseBulk, 4, 750, 10, 10, V.Compatible, 0, C.GrossMass)]
        [TestCase(F.LooseBulk, 1, 999, 10, 8, V.Compatible, 0, C.Volume)]
        [TestCase(F.LooseBulk, int.MaxValue, int.MaxValue, int.MaxValue, 0, V.Compatible, int.MaxValue, C.GrossMass)]
        [TestCase(F.LooseBulk, -1, 1, 1, 0, V.Compatible, null, C.InvalidInput)]
        [TestCase(F.LooseBulk, 1, 0, 1, 0, V.Compatible, null, C.InvalidInput)]
        [TestCase(F.LooseBulk, 1, 1, -1, 0, V.Compatible, null, C.InvalidInput)]
        [TestCase(F.LooseBulk, 1, 1, 1, -1, V.Compatible, null, C.InvalidInput)]
        [TestCase((F)8, -1, 0, 0, 0, V.Unknown, null, C.None)]
        [TestCase(F.LooseBulk | F.Pallets, 4, 750, 10, 7, V.Compatible, 3, C.Both)]
        public void CalculatesWholeKilograms(F? declared, int liters, int density, int gross, int tare,
            V verdict, int? kg, C reason)
        {
            var result = BulkPayloadLimit.Calculate(declared, liters, density, gross, tare);
            Assert.That(result.Fit, Is.EqualTo(verdict));
            Assert.That(result.PayloadKg, Is.EqualTo(kg));
            Assert.That(result.Reason, Is.EqualTo(reason));
        }
    }
}
