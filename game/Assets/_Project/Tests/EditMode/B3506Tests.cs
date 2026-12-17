using NUnit.Framework;
using static Game.Gameplay.QuarryBeltRestart;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic minutes, masses and rates.
    public class B3506Tests
    {
        const Feature Bulk = Feature.LooseBulk;
        static readonly Pause[] Empty = new Pause[0];

        static void Check(Outcome expected, long? minute, (Outcome Status, long? FinishMinute) result)
        {
            Assert.AreEqual(expected, result.Status);
            Assert.AreEqual(minute, result.FinishMinute);
        }

        [Test]
        public void RoundsUpOnce()
        {
            Check(Outcome.Completed, 16, Calculate(Bulk, 10, 51, 10, Empty));
        }

        [Test]
        public void PreservesProgressAndInputAcrossOverlaps()
        {
            var pauses = new[] { new Pause("Z", 14, 18), new Pause("B", 12, 16),
                new Pause("A", 12, 13), new Pause("C", 18, 19) };
            var original = (Pause[])pauses.Clone();
            Check(Outcome.Completed, 23, Calculate(Bulk, 10, 51, 10, pauses));
            CollectionAssert.AreEqual(original, pauses);
        }

        [Test]
        public void IgnoresPauseAtFinish()
        {
            Check(Outcome.Completed, 15, Calculate(Bulk, 10, 50, 10,
                new[] { new Pause("A", 15, long.MaxValue) }));
        }

        [Test]
        public void StartsDuringPause()
        {
            Check(Outcome.Completed, 14, Calculate(Bulk, 10, 20, 10,
                new[] { new Pause("A", 1, 10), new Pause("B", 8, 12) }));
        }

        [Test]
        public void ZeroTargetIsReadyDuringPause()
        {
            Check(Outcome.Completed, 10, Calculate(Bulk, 10, 0, 10,
                new[] { new Pause("A", 8, 12) }));
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            Check(Outcome.Unknown, null, Calculate(null, 0, 1, 0, null));
            Check(Outcome.Unknown, null, Calculate((Feature)8, 0, 1, 1, Empty));
        }

        [Test]
        public void IncompatibleSkipsValidation()
        {
            Check(Outcome.Incompatible, null, Calculate(Feature.Pallets, 0, 1, 0, null));
        }

        [Test]
        public void RejectsInvalidParameters()
        {
            Check(Outcome.InvalidInput, null, Calculate(Bulk, -1, 1, 1, Empty));
            Check(Outcome.InvalidInput, null, Calculate(Bulk, 0, -1, 1, Empty));
            Check(Outcome.InvalidInput, null, Calculate(Bulk, 0, 1, 0, Empty));
            Check(Outcome.InvalidInput, null, Calculate(Bulk, 0, 1, -1, Empty));
            Check(Outcome.InvalidInput, null, Calculate(Bulk, 0, 1, 1, null));
        }

        [Test]
        public void ValidatesEvenFuturePauses()
        {
            foreach (var pause in new[] { new Pause(" ", 2, 3), new Pause("", 2, 3),
                new Pause(null, 2, 3), new Pause("A", -1, 2), new Pause("A", 2, 2),
                new Pause("A", 3, 2) })
                Check(Outcome.InvalidInput, null, Calculate(Bulk, 0, 1, 1, new[] { pause }));
        }

        [Test]
        public void HandlesMaximumValues()
        {
            Check(Outcome.Completed, long.MaxValue, Calculate(Bulk, 0, long.MaxValue, 1, Empty));
            Check(Outcome.Completed, 2, Calculate(Bulk, 0, long.MaxValue, long.MaxValue - 1, Empty));
        }

        [Test]
        public void NoRepresentableFinish()
        {
            Check(Outcome.NoSolution, null, Calculate(Bulk, long.MaxValue, 1, 1, Empty));
            Check(Outcome.NoSolution, null, Calculate(Bulk, 0, 2, 1,
                new[] { new Pause("A", 1, long.MaxValue) }));
        }
    }
}
