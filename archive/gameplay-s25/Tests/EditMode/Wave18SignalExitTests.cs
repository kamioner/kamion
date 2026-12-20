using NUnit.Framework;
using static Game.Gameplay.SignalExit;
using static Game.Gameplay.SignalExit.Decision;
using static Game.Gameplay.SignalExit.Phase;
using Game.Gameplay;

namespace Game.Tests
{
    public class Wave18SignalExitTests
    {
        // WORKING_VALUE: signal_queue ticks 0..4, then a synthetic two-car continuation.
        [Test]
        public void SignalQueue_FirstEntersOnceAndClearsOnRed_SecondWaits()
        {
            var connector = new SignalExit();
            var first = new Approach(connector);
            var second = new Approach(connector);

            void Tick(Phase phase, float rear, float front, Decision lead, Decision next, bool cleared = false)
            {
                Assert.AreEqual(lead, first.Step(phase, true, rear, front, cleared));
                Assert.AreEqual(next, second.Step(phase, true, rear, front));
                Assert.AreEqual(State.Waiting, second.Status);
            }

            Tick(Red, 14, 20, HoldSignal, HoldSignal);
            Tick(Green, 14, 20, HoldQueue, HoldQueue);
            Tick(Yellow, 21, 27, HoldSignal, HoldSignal);
            Tick(Off, 21, 27, HoldUnknown, HoldUnknown);
            Assert.AreEqual(State.Waiting, first.Status);
            Tick(Green, 21, 27, Enter, HoldQueue);
            Tick(Green, 21, 27, Continue, HoldQueue);
            Tick(Red, 21, 27, Continue, HoldSignal);
            Assert.AreEqual(State.Crossing, first.Status);
            Tick(Red, 21, 27, Leave, HoldSignal, cleared: true);
            Tick(Red, 21, 27, Done, HoldSignal);
            Assert.AreEqual(State.Cleared, first.Status);
            Assert.AreEqual(Done, first.Step(Green, true, 21, 27));
            Assert.AreEqual(Enter, second.Step(Green, true, 21, 27));
        }

        // WORKING_VALUE: closed endpoints and missing observations on the same approach.
        [Test]
        public void WaitingRequiresFreshCompleteData()
        {
            var car = new Approach(new SignalExit());
            Assert.AreEqual(HoldQueue, car.Step(Green, true, 20, 26));
            Assert.AreEqual(HoldQueue, car.Step(Green, true, 4, 10));
            Assert.AreEqual(HoldUnknown, car.Step(Unknown, true, 21, 27));
            Assert.AreEqual(HoldUnknown, car.Step(Green, false, 21, 27));
            Assert.AreEqual(HoldUnknown, car.Step(Green, true, null, 27));
            Assert.AreEqual(HoldUnknown, car.Step(Red, true, 21, null));
            Assert.AreEqual(HoldUnknown, car.Step(Green, true, 27, 21));
            Assert.AreEqual(HoldUnknown, car.Step(Green, true, float.NaN, 27));
            Assert.AreEqual(HoldUnknown, car.Step(Green, true, 21, float.PositiveInfinity));
            Assert.AreEqual(State.Waiting, car.Status);
            Assert.AreEqual(Enter, car.Step(Green, true, 21, 27));
            Assert.AreEqual(Continue, car.Step(Unknown, false, null, null));
        }
    }
}
