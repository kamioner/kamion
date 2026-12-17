using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using W = Game.Gameplay.BulkFillClock.Window;
using S = Game.Gameplay.BulkFillClock.Status;

namespace Game.Tests.EditMode
{
    public class B1807Tests
    {
        // WORKING_VALUE
        private static W[] Schedule() => new[] { new W(2, 5, 2), new W(5, 7, 0), new W(10, 12, 4) };

        private static void Check(F? declared, long target, W[] windows, S state,
            long? second = null, long? kg = null)
        {
            var result = BulkFillClock.Calculate(declared, target, windows);
            Assert.That(result.State, Is.EqualTo(state));
            Assert.That(result.CompletionSecond, Is.EqualTo(second));
            Assert.That(result.RemainingKg, Is.EqualTo(kg));
        }

        [Test]
        public void DeclarationTakesPriority()
        {
            foreach (long target in new long[] { 6, 11, 17 })
            {
                Check(null, target, Schedule(), S.Unknown);
                Check(F.None, target, Schedule(), S.Incompatible);
            }
            Check(null, 0, null, S.Unknown);
            Check(F.None, 0, null, S.Incompatible);
            Check((F)8, 1, Schedule(), S.Unknown);
        }

        [Test]
        public void RoundsUpAcrossPauseAndGapWithoutChangingInput()
        {
            var windows = Schedule();
            Check(F.LooseBulk, 6, windows, S.Complete, 5, 0);
            Check(F.LooseBulk, 7, windows, S.Complete, 11, 0);
            Check(F.LooseBulk, 11, windows, S.Complete, 12, 0);
            Check(F.LooseBulk, 17, windows, S.Incomplete, null, 3);
            Assert.That(windows, Is.EqualTo(Schedule()));
        }

        [Test]
        public void NoFlowLeavesWholeTarget()
        {
            Check(F.LooseBulk, 7, new[] { new W(1, 5, 0) }, S.Incomplete, null, 7);
            Check(F.LooseBulk, 7, System.Array.Empty<W>(), S.Incomplete, null, 7);
        }

        [Test]
        public void ValidatesEvenAfterCompletion()
        {
            Check(F.LooseBulk, 0, Schedule(), S.InvalidInput);
            Check(F.LooseBulk, 1, null, S.InvalidInput);
            foreach (var bad in new[] { new W(-1, 1, 1), new W(1, 1, 1), new W(2, 1, 1), new W(0, 1, -1) })
                Check(F.LooseBulk, 1, new[] { bad }, S.InvalidInput);
            Check(F.LooseBulk, 1, new[] { new W(1, 3, 1), new W(2, 4, 1) }, S.InvalidInput);
            Check(F.LooseBulk, 1, new[] { new W(3, 4, 1), new W(0, 2, 1) }, S.InvalidInput);
        }

        [Test]
        public void AvoidsOverflowAtLongLimits()
        {
            const long max = long.MaxValue;
            Check(F.LooseBulk, max, new[] { new W(0, max, max) }, S.Complete, 1, 0);
            Check(F.LooseBulk, max, new[] { new W(0, max - 1, 1), new W(max - 1, max, 1) },
                S.Complete, max, 0);
        }
    }
}
