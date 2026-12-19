using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.MicrofilmReturnRack;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B8413Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Check(RackType[] types, Outcome status, long? spaces = null,
            int limit = 1000, CargoFit.Feature? declared = Pallets,
            CargoFit.Verdict fit = CargoFit.Verdict.Compatible)
        {
            var result = Calculate(declared, limit, types);
            Assert.That(result.Fit, Is.EqualTo(fit));
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.PalletSpaces, Is.EqualTo(spaces));
        }

        [Test]
        public void SeparateTypesAndRepeatWithoutMutatingInput()
        {
            var types = new[] { new RackType("b", 4, 600, 200), new RackType("B", 2, 600, 200) };
            var original = (RackType[])types.Clone();
            Check(types, Outcome.Success, 3);
            Check(types, Outcome.Success, 3);
            Assert.That(types, Is.EqualTo(original));
        }

        [Test]
        public void FirstExactlyAtLimitRequiresAnotherSpaceForSecond()
        {
            Check(new[] { new RackType("A", 1, 1000, 1) }, Outcome.Success, 1);
            Check(new[] { new RackType("A", 2, 1000, 1) }, Outcome.Success, 2);
        }

        [Test]
        public void NoRacksNeedNoSpaces()
        {
            Check(Array.Empty<RackType>(), Outcome.Success, 0);
            Check(new[] { new RackType("A", 0, 1001, 1) }, Outcome.Success, 0);
        }

        [Test]
        public void TooTallHasNoPartialResult()
        {
            Check(new[] { new RackType("A", 1, 500, 100), new RackType("B", 1, 1001, 1) },
                Outcome.Infeasible);
        }

        [Test]
        public void RejectInvalidDefinitionsEvenAfterTooTallRack()
        {
            Check(null, Outcome.InvalidData);
            Check(Array.Empty<RackType>(), Outcome.InvalidData, limit: 0);
            Check(new[] { new RackType(" ", 1, 1, 1) }, Outcome.InvalidData);
            Check(new[] { new RackType("A", -1, 1, 1) }, Outcome.InvalidData);
            Check(new[] { new RackType("A", 1, 0, 1) }, Outcome.InvalidData);
            Check(new[] { new RackType("A", 1, 1, 0) }, Outcome.InvalidData);
            Check(new[] { new RackType("A", 1, 1001, 1), new RackType("A", 0, 1, 1) },
                Outcome.InvalidData);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Check(null, Outcome.NotEvaluated, declared: null, fit: CargoFit.Verdict.Unknown);
            Check(null, Outcome.NotEvaluated, declared: (CargoFit.Feature)8, fit: CargoFit.Verdict.Unknown);
            Check(null, Outcome.NotEvaluated, declared: CargoFit.Feature.None, fit: CargoFit.Verdict.Incompatible);
            Check(Array.Empty<RackType>(), Outcome.Success, 0, declared: Pallets | CargoFit.Feature.LooseBulk);
        }

        [Test]
        public void LargeCountsAndCapacityStayExact()
        {
            const int max = int.MaxValue;
            Check(new[] { new RackType("A", max, 1, 1) }, Outcome.Success, 1, max);
            Check(new[] { new RackType("A", max, max, 1), new RackType("B", max, max, 1) },
                Outcome.Success, 2L * max, max);
        }
    }
}
