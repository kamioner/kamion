using Game.Gameplay;
using NUnit.Framework;
using Box = Game.Gameplay.NewsprintDropBox;
using Decision = Game.Gameplay.NewsprintDropBox.Decision;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    public sealed class B4010Tests
    {
        // WORKING_VALUE: syntetyczne ID i liczby miejsc.
        static void Verify(Box.Result result, Verdict status, Decision? outcome, int deposited, int returned)
        {
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.Outcome, Is.EqualTo(outcome));
            Assert.That(result.Deposited, Is.EqualTo(deposited));
            Assert.That(result.Returned, Is.EqualTo(returned));
        }

        [TestCase(false, "B", 5, 4, 2, Decision.NoConsent, 0, 2)]
        [TestCase(true, "a", 5, 4, 2, Decision.PointMismatch, 0, 2)]
        [TestCase(true, "A", 5, 4, 2, Decision.InsufficientSpace, 0, 2)]
        [TestCase(true, "A", 0, 0, 1, Decision.InsufficientSpace, 0, 1)]
        [TestCase(true, "A", 5, 3, 2, Decision.Deposited, 2, 0)]
        [TestCase(true, "A", int.MaxValue, 1, int.MaxValue, Decision.InsufficientSpace, 0, int.MaxValue)]
        [TestCase(true, "A", int.MaxValue, 0, int.MaxValue, Decision.Deposited, int.MaxValue, 0)]
        public void WholeBatch(bool consent, string boxId, int capacity, int occupied, int batch,
            Decision expected, int deposited, int returned)
        {
            var result = Box.Check(Feature.Pallets, consent, "A", boxId, capacity, occupied, batch);
            Verify(result, Verdict.Compatible, expected, deposited, returned);
        }

        [TestCase(null, "A", 5, 0, 1)]
        [TestCase("", "A", 5, 0, 1)]
        [TestCase("A", " ", 5, 0, 1)]
        [TestCase("A", "A", -1, 0, 1)]
        [TestCase("A", "A", 5, -1, 1)]
        [TestCase("A", "A", 5, 6, 1)]
        [TestCase("A", "A", 5, 0, 0)]
        [TestCase("A", "A", 5, 0, -1)]
        public void InvalidInput(string point, string box, int capacity, int occupied, int batch)
        {
            Verify(Box.Check(Feature.Pallets, true, point, box, capacity, occupied, batch),
                Verdict.Compatible, Decision.InvalidData, 0, 0);
        }

        [TestCase(null, Verdict.Unknown)]
        [TestCase((Feature)128, Verdict.Unknown)]
        [TestCase(Feature.Refrigeration, Verdict.Incompatible)]
        public void CargoBeforeValidation(Feature? declared, Verdict expected)
        {
            Verify(Box.Check(declared, false, null, null, -1, -1, -1), expected, null, 0, 0);
        }

        [Test]
        public void RepeatedPointUsesCurrentOccupancy()
        {
            const Feature declared = Feature.Pallets | Feature.Refrigeration;
            var first = Box.Check(declared, true, "A", "A", 5, 0, 3);
            Verify(first, Verdict.Compatible, Decision.Deposited, 3, 0);
            Verify(Box.Check(declared, true, "A", "A", 5, first.Deposited, 3),
                Verdict.Compatible, Decision.InsufficientSpace, 0, 3);
        }
    }
}
