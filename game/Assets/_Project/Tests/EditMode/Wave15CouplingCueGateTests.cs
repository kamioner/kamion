using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class Wave15CouplingCueGateTests
    {
        // WORKING_VALUE: synthetic FifthWheel.Coupled samples.
        [Test]
        public void OnlyClosuresEmitPulses()
        {
            var gate = new CouplingCueGate();
            var states = new[] { false, true, true, false, true };
            Assert.That(System.Array.ConvertAll(states, gate.Step),
                Is.EqualTo(new[] { false, true, false, false, true }));
        }

        [Test]
        public void LoadedCoupledVehicleIsSilentUntilRecoupled()
        {
            var gate = new CouplingCueGate();
            Assert.That(gate.Step(true), Is.False);
            Assert.That(gate.Step(true), Is.False);
            Assert.That(gate.Step(false), Is.False);
            Assert.That(gate.Step(false), Is.False);
            Assert.That(gate.Step(true), Is.True);
        }

        [Test]
        public void ResetDiscardsOpenStateBeforeLoadingCoupledVehicle()
        {
            var gate = new CouplingCueGate();
            gate.Step(false);
            gate.Reset();
            Assert.That(gate.Step(true), Is.False);
            Assert.That(gate.Step(false), Is.False);
            Assert.That(gate.Step(true), Is.True);
        }
    }
}
