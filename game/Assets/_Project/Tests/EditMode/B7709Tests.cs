using NUnit.Framework;
using Game.Gameplay;
using Bay = Game.Gameplay.CulletBay.Bay;
using Outcome = Game.Gameplay.CulletBay.Outcome;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // All example data are WORKING_VALUE.
    public class B7709Tests
    {
        private static void Check(Outcome status, Bay[] bays, string id = null, long? free = null,
            long load = 5, string color = "green", Feature? declared = Feature.LooseBulk,
            Verdict verdict = Verdict.Compatible)
        {
            var result = CulletBay.Select(declared, color, load, bays);
            Assert.AreEqual(verdict, result.Verdict);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(id, result.BayId);
            Assert.AreEqual(free, result.FreeAfterG);
        }

        [Test]
        public void SavesEmptyBayThenMinimizesRemainingSpace()
        {
            Check(Outcome.Selected, new[] { new Bay("empty", 5), new Bay("wide", 20, 1, "green"),
                new Bay("tight", 10, 4, "green"), new Bay("other", 6, 1, "Green") },
                "tight", 1, declared: Feature.LooseBulk | Feature.Pallets);
        }

        [Test]
        public void ExactFitAndOrdinalTieAreRepeatable()
        {
            var bays = new[] { new Bay("a", 9, 4, "green"), new Bay("Z", 8, 3, "green") };
            Check(Outcome.Selected, bays, "Z", 0);
            Check(Outcome.Selected, bays, "Z", 0);
            Assert.AreEqual("a", bays[0].Id);
            Assert.AreEqual(3L, bays[1].StoredG);
            Check(Outcome.Selected, new[] { bays[1], bays[0] }, "Z", 0);
        }

        [Test]
        public void FallsBackToTightestEmptyBay()
        {
            Check(Outcome.Selected, new[] { new Bay("A", 10), new Bay("B", 5),
                new Bay("C", 10, 6, "green") }, "B", 0);
        }

        [Test]
        public void CannotSplitOrMixColors()
        {
            Check(Outcome.NoFit, new[] { new Bay("A", 3), new Bay("B", 6, 3, "green"),
                new Bay("C", 10, 2, "brown") });
            Check(Outcome.NoFit, new Bay[0]);
        }

        [Test]
        public void HandlesMaximumMassWithoutOverflow()
        {
            Check(Outcome.NoFit, new[] { new Bay("A", long.MaxValue, 1, "green") }, load: long.MaxValue);
            Check(Outcome.Selected, new[] { new Bay("A", long.MaxValue) }, "A", 0, long.MaxValue);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            Check(Outcome.Blocked, null, declared: null, verdict: Verdict.Unknown);
            Check(Outcome.Blocked, null, declared: (Feature)12, verdict: Verdict.Unknown);
            Check(Outcome.Blocked, null, declared: Feature.None, verdict: Verdict.Incompatible);
        }

        [Test]
        public void RejectsInvalidLoadAndMissingDefinitions()
        {
            Check(Outcome.InvalidData, null);
            Check(Outcome.InvalidData, new Bay[0], load: 0);
            Check(Outcome.InvalidData, new Bay[0], load: long.MinValue);
            Check(Outcome.InvalidData, new Bay[0], color: " ");
            Check(Outcome.InvalidData, new Bay[0], color: null);
        }

        [Test]
        public void ValidatesEveryDefinitionEvenAfterExactFit()
        {
            foreach (var bad in new[] { new Bay("A", 9), new Bay(null, 1), new Bay(" ", 1),
                new Bay(" B", 1), new Bay("B", 0), new Bay("B", 1, -1, "green"),
                new Bay("B", 1, 2, "brown"), new Bay("B", 1, 1), new Bay("B", 1, 1, " "),
                new Bay("B", 1, 0, "green") })
                Check(Outcome.InvalidData, new[] { new Bay("A", 5), bad });
        }
    }
}
