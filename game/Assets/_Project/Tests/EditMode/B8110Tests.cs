using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardWindHold;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic contract times in simulation minutes.
    public class B8110Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static void Check(long arrival, long open, long close, long duration,
            Hold[] holds, Status expected, long? start = null)
        {
            var result = Find(Pallets, arrival, open, close, duration, holds);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(expected, result.Operation.Value.State);
            Assert.AreEqual(start, result.Operation.Value.Start);
            Assert.AreEqual(start + duration, result.Operation.Value.End);
            Assert.AreEqual(start - arrival, result.Operation.Value.WaitMinutes);
        }

        [Test]
        public void NestedAndTouchingHoldsPreserveInputAndRepeat()
        {
            var holds = new[] { new Hold("z", 20, 25), new Hold("A", 12, 20),
                new Hold("a", 12, 14), new Hold("b", 15, 17) };
            var original = (Hold[])holds.Clone();
            Check(10, 10, 40, 5, holds, Status.Scheduled, 25);
            Check(10, 10, 40, 5, holds, Status.Scheduled, 25);
            for (int i = 0; i < holds.Length; i++)
                Assert.AreEqual(original[i], holds[i]);
        }

        [Test]
        public void ExactGapAndOpeningWait()
        {
            Check(8, 10, 30, 5, new[] { new Hold("x", 15, 28) }, Status.Scheduled, 10);
            Check(15, 10, 30, 5, new[] { new Hold("x", 9, 15) }, Status.Scheduled, 15);
        }

        [Test]
        public void EndsAtClosingAcrossMidnight()
        {
            Check(1435, 1430, 1450, 10, new[] { new Hold("x", 1438, 1440) },
                Status.Scheduled, 1440);
        }

        [Test]
        public void LateOrFragmentedWindow()
        {
            Check(31, 10, 30, 1, new Hold[0], Status.NoSlot);
            Check(30, 10, 30, 1, new Hold[0], Status.NoSlot);
            Check(10, 10, 30, 10, new[] { new Hold("x", 19, 21) }, Status.NoSlot);
        }

        [Test]
        public void ExtremeTimes()
        {
            const long max = long.MaxValue;
            Check(max - 1, 0, max, 1, new Hold[0], Status.Scheduled, max - 1);
            Check(max - 1, 0, max, max, new Hold[0], Status.NoSlot);
        }

        [Test]
        public void InvalidTimesAndDefinitions()
        {
            var empty = new Hold[0];
            Check(-1, 0, 5, 1, empty, Status.InvalidData);
            Check(0, -1, 5, 1, empty, Status.InvalidData);
            Check(0, 5, 5, 1, empty, Status.InvalidData);
            Check(0, 0, 5, 0, empty, Status.InvalidData);
            Check(0, 0, 5, 1, null, Status.InvalidData);
            Check(0, 0, 5, 1, new[] { default(Hold) }, Status.InvalidData);
            Check(0, 0, 5, 1, new[] { new Hold(" ", 1, 2) }, Status.InvalidData);
            Check(0, 0, 5, 1, new[] { new Hold("x", -1, 2) }, Status.InvalidData);
            Check(0, 0, 5, 1, new[] { new Hold("x", 2, 2) }, Status.InvalidData);
            Check(0, 0, 5, 1, new[] { new Hold("x", 4, 3) }, Status.InvalidData);
            Check(9, 0, 5, 1, new[] { new Hold("x", 6, 7), new Hold("x", 8, 9) },
                Status.InvalidData);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var missing = Find(null, -1, 0, 0, 0, null);
            var unknown = Find((CargoFit.Feature)9, -1, 0, 0, 0, null);
            var incompatible = Find(CargoFit.Feature.None, -1, 0, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, missing.Verdict);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.AreEqual(null, missing.Operation);
            Assert.AreEqual(null, unknown.Operation);
            Assert.AreEqual(null, incompatible.Operation);
        }
    }
}
