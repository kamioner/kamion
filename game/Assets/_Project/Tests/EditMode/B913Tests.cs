using System.Collections.Generic;
using Game.Gameplay;
using Game.Vehicle.Physics;
using NUnit.Framework;

namespace Game.Tests
{
    public class B913Tests
    {
        // WORKING_VALUE: impose governor thresholds directly, no wheel demand or leakage.
        readonly AirSystemDefinition config = new AirSystemDefinition { baselineConsumptionLpm = 0 };
        readonly WheelGroup wheels = new WheelGroup(new AxleDefinition[0], null, new SolverSettings(), null, 0, 0, "");
        AirBrakeSystem air;
        TruckAudioController.PurgeReader reader;
        readonly List<string> events = new List<string>();

        [SetUp]
        public void Start()
        {
            air = new AirBrakeSystem(config, new BrakeSystemDefinition());
            reader = default;
            events.Clear();
            Read("init");
        }

        void Step(double pressure)
        {
            air.Supply = pressure;
            air.Update(0.01, config.compressorRatedRpm, true, 0, false, false, wheels);
        }

        void Read(string label)
        {
            int count = reader.Drain(air);
            for (int i = 0; i < count; i++) events.Add(label);
            TestContext.WriteLine($"{label} loaded={air.CompressorLoaded} pulses={count}");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TwoCycles(bool everyStep)
        {
            Step(config.cutOutBar);
            Read("steady");
            Step(config.cutInBar - 1);
            Read("load1");
            Step(config.cutOutBar);
            Read("cut1");
            Step(config.cutInBar - 1);
            if (everyStep) Read("load2");
            Step(config.cutOutBar);
            Read("cut2");
            Read("repeat");
            Step(config.cutOutBar);
            Read("steady");
            CollectionAssert.AreEqual(new[] { "cut1", "cut2" }, events);
        }

        [Test]
        public void BatchThenRestart()
        {
            for (int i = 0; i < 2; i++)
            {
                Step(config.cutInBar - 1);
                Step(config.cutOutBar);
            }
            Read("batch");
            Read("repeat");
            Step(config.cutInBar - 1);
            Read("loaded");
            Step(config.cutOutBar);
            air.Charge(config.cutOutBar);
            Read("restart");
            Step(config.cutInBar - 1);
            Step(config.cutOutBar);
            Read("next");
            CollectionAssert.AreEqual(new[] { "batch", "batch", "next" }, events);
        }
    }
}
