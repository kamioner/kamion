using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CycleStageWaveDrop;
using static Game.Gameplay.CargoFit;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B8902Tests
    {
        static Group Wave(string id, long start, params long[] sectors) => new Group(id, start, sectors);

        static void Expect(Result result, Verdict fit, Outcome status, string id = null, long? minute = null)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.LimitingGroupId);
            Assert.AreEqual(minute, result.LatestUnloadStartMinute);
        }

        [Test]
        public void AcrossMidnight()
        {
            var groups = new[] { Wave("A", 1430, 20, 15), Wave("B", 1440, 30) };
            Expect(Calculate(Feature.Pallets, groups, 7, 8), Verdict.Compatible, Outcome.Feasible, "A", 1450);
        }

        [TestCase(5, Outcome.Feasible, 0)]
        [TestCase(6, Outcome.InsufficientTime, -1)]
        public void LaterWaveArrivesFirst(int setup, Outcome status, int deadline)
        {
            var groups = new[] { Wave("A", 0, 20), Wave("B", 4, 2, 4) };
            Expect(Calculate(Feature.Pallets, groups, setup, 5), Verdict.Compatible, status, "B", deadline);
        }

        [Test]
        public void FitBeforeValidation()
        {
            Expect(Calculate(null, null, 0, 0), Verdict.Unknown, Outcome.NotPlanned);
            Expect(Calculate((Feature)8, null, 0, 0), Verdict.Unknown, Outcome.NotPlanned);
            Expect(Calculate(Feature.None, null, 0, 0), Verdict.Incompatible, Outcome.NotPlanned);
        }

        [Test]
        public void InvalidInputs()
        {
            void Invalid(Group[] groups, long setup = 0, long unload = 0) =>
                Expect(Calculate(Feature.Pallets, groups, setup, unload), Verdict.Compatible, Outcome.InvalidData);

            var a = Wave("A", 0, 1);
            Invalid(null);
            Invalid(Array.Empty<Group>());
            Invalid(new[] { a, a });
            Invalid(new[] { Wave(" ", 0, 1) });
            Invalid(new[] { Wave("A", -1, 1) });
            Invalid(new[] { Wave("A", 0, null) });
            Invalid(new[] { Wave("A", 0) });
            Invalid(new[] { a, Wave("B", 0, 5, -1) });
            Invalid(new[] { a }, -1);
            Invalid(new[] { a }, 0, -1);
            Invalid(new[] { a, Wave("B", long.MaxValue, 1) });
            Invalid(new[] { a }, long.MaxValue, long.MaxValue);
        }

        [Test]
        public void MaximumArrivalIsValid()
        {
            Expect(Calculate(Feature.Pallets, new[] { Wave("A", long.MaxValue - 1, 1) }, 0, 0),
                Verdict.Compatible, Outcome.Feasible, "A", long.MaxValue);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesInputIntact()
        {
            var sectors = new long[] { 7, 3 };
            var groups = new[] { Wave("a", 0, sectors), Wave("Z", 5, 5) };
            for (int i = 0; i < 2; i++)
                Expect(Calculate(Feature.Pallets, groups, 1, 2), Verdict.Compatible, Outcome.Feasible, "Z", 7);
            Assert.AreEqual("a", groups[0].Id);
            CollectionAssert.AreEqual(new long[] { 7, 3 }, sectors);
        }
    }
}
