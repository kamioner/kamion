using Game.Controls;
using NUnit.Framework;

namespace Game.Tests
{
    public class B911Tests
    {
        // WORKING_VALUE: sample at half the neutral threshold.
        static DriverIntent Sample(HShifterMapper mapper, bool high, params int[] gates)
        {
            var down = new bool[mapper.GatesPerRange];
            foreach (int gate in gates) down[gate - 1] = true;
            var intent = new DriverIntent();
            int slot = HShifterMapper.Slot(down, down.Length, false);
            mapper.Update(mapper.NeutralHoldS / 2, slot, high, ref intent);
            UnityEngine.Debug.Log($"B911 high={high} gates=[{string.Join(",", gates)}] slot={slot} gear={mapper.EngagedGear} selector={intent.Selector} delta={intent.ShiftDelta} target={intent.TargetGear}");
            return intent;
        }

        static void Quiet(DriverIntent intent)
        {
            Assert.AreEqual(SelectorRequest.None, intent.Selector);
            Assert.AreEqual(0, intent.ShiftDelta);
            Assert.AreEqual(0, intent.TargetGear);
        }

        [TestCase(false, 2, 4)]
        [TestCase(false, 4, 2)]
        [TestCase(true, 2, 4)]
        [TestCase(true, 4, 2)]
        public void ConflictHoldsGearUntilOneGateRemains(bool high, int first, int last)
        {
            var mapper = new HShifterMapper();
            int offset = high ? mapper.GatesPerRange : 0;
            Sample(mapper, high, 3);
            var conflict = new DriverIntent[3];
            var held = new int[conflict.Length];
            for (int i = 0; i < conflict.Length; i++)
            {
                conflict[i] = Sample(mapper, high, first, last);
                held[i] = mapper.EngagedGear;
            }
            var resolved = Sample(mapper, high, last);
            var stable = Sample(mapper, high, last);

            // Assert after replay so even a failing run records the entire sequence.
            for (int i = 0; i < conflict.Length; i++)
            {
                Assert.AreEqual(offset + 3, held[i]);
                Quiet(conflict[i]);
            }
            Assert.AreEqual(SelectorRequest.None, resolved.Selector);
            Assert.AreEqual(last - 3, resolved.ShiftDelta);
            Assert.AreEqual(offset + last, resolved.TargetGear);
            Assert.AreEqual(offset + last, mapper.EngagedGear);
            Quiet(stable);
        }

        [Test]
        public void EmptyGatesRequestNeutralOnceAfterContinuousHold()
        {
            var mapper = new HShifterMapper();
            Sample(mapper, false, 3);
            Quiet(Sample(mapper, false));
            Assert.AreEqual(3, mapper.EngagedGear);
            var neutral = Sample(mapper, false);
            Assert.AreEqual(SelectorRequest.Neutral, neutral.Selector);
            Assert.AreEqual(0, neutral.TargetGear);
            Assert.AreEqual(0, neutral.ShiftDelta);
            Assert.AreEqual(0, mapper.EngagedGear);
            Quiet(Sample(mapper, false));
        }
    }
}
