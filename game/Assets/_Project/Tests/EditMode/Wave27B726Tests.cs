using Game.Controls;
using NUnit.Framework;
using Phase = Game.Controls.Wave27ReconnectGate.Phase;
using Pause = Game.Controls.Wave27ReconnectGate.PauseRequest;

public sealed class Wave27B726Tests
{
    Wave27ReconnectGate gate;
    int stops;

    [SetUp]
    public void StartSession()
    {
        stops = 0;
        gate = new Wave27ReconnectGate(() => stops++);
    }

    void Step(bool connected, Phase phase, Pause pause, int stopCount, bool blocked,
        bool confirm = false, bool selected = true, bool otherPause = false)
    {
        // WORKING_VALUE: synthetic input including a one-shot command.
        var sample = new DriverIntent { Steer = -0.5f, Throttle = 1f, ToggleParkingBrake = true };
        var intent = sample;
        var result = gate.Tick(selected, connected, confirm, otherPause, ref intent);
        TestContext.WriteLine($"wheel={selected} connected={connected} confirm={confirm} other={otherPause} " +
            $"-> {gate.State} pause={result} Stop={stops} throttle={intent.Throttle}");
        Assert.AreEqual(phase, gate.State);
        Assert.AreEqual(pause, result);
        Assert.AreEqual(stopCount, stops);
        Assert.AreEqual(blocked ? default(DriverIntent) : sample, intent);
    }

    [Test]
    public void EachLossRequiresFreshConfirmationAfterReturn()
    {
        Step(false, Phase.Inactive, Pause.None, 0, true);
        Step(true, Phase.Driving, Pause.None, 0, false);
        Step(false, Phase.Disconnected, Pause.Acquire, 1, true);
        Step(false, Phase.Disconnected, Pause.None, 1, true, confirm: true);
        Step(true, Phase.AwaitingConfirmation, Pause.None, 1, true, confirm: true);
        Step(true, Phase.AwaitingConfirmation, Pause.None, 1, true);
        Step(true, Phase.Driving, Pause.Release, 1, false, confirm: true);
        Step(false, Phase.Disconnected, Pause.Acquire, 2, true);
        Step(true, Phase.AwaitingConfirmation, Pause.None, 2, true);
        Step(false, Phase.Disconnected, Pause.None, 3, true);
    }

    [Test]
    public void ReleasingWheelPauseLeavesOtherPauseBlockingInput()
    {
        Step(true, Phase.Driving, Pause.None, 0, false);
        Step(false, Phase.Disconnected, Pause.Acquire, 1, true, otherPause: true);
        Step(true, Phase.AwaitingConfirmation, Pause.None, 1, true, otherPause: true);
        Step(true, Phase.Driving, Pause.Release, 1, true, confirm: true, otherPause: true);
        Step(true, Phase.Driving, Pause.None, 1, true, otherPause: true);
        Step(true, Phase.Driving, Pause.None, 1, false);
    }

    [Test]
    public void KeyboardIgnoresWheelAndExplicitSwitchReleasesWheelPause()
    {
        Step(true, Phase.Inactive, Pause.None, 0, false, selected: false);
        Step(false, Phase.Inactive, Pause.None, 0, false, selected: false);
        Step(true, Phase.Driving, Pause.None, 0, false);
        Step(false, Phase.Disconnected, Pause.Acquire, 1, true);
        Step(false, Phase.Inactive, Pause.Release, 1, false, selected: false);
        Step(true, Phase.Inactive, Pause.None, 1, false, selected: false);
    }
}
