#if UNITY_EDITOR
using Game.Controls;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;

namespace Game.Tests
{
    public class WheelLabPlayTests
    {
        [Test]
        public void DrivingLabWheelStopsAtPause()
        {
            var root = new GameObject("Lab wheel fixture");
            root.SetActive(false);
            var lab = root.AddComponent<DrivingLabBootstrap>();
            var wheel = lab.PcWheel;
            using var device = new SyntheticWheel(0xc24f);
            var sink = new RecordingForceFeedbackSink();
            wheel.Sink = sink;
            var intent = new DriverIntent();
            void Tick()
            {
                wheel.Input.Sample(.01f, default, ref intent);
                wheel.StepForceFeedback(.01f, true, 15, -100, 20, 20000, 20000);
            }
            float scale = Time.timeScale;
            try
            {
                device.Send(128, 255, 255, 255);
                for (int i = 0; i < 100; i++) Tick();
                Assert.Less(sink.Last, 0);
                var recorder = Recorder.Get("GC.Alloc");
                recorder.enabled = false;
                recorder.FilterToCurrentThread();
                recorder.enabled = true;
                for (int i = 0; i < 1000; i++) Tick();
                recorder.enabled = false;
                int count = recorder.sampleBlockCount;
                recorder.CollectFromAllThreads();
                Assert.Zero(count);
                Time.timeScale = 0;
                wheel.UpdateOutput(Time.timeScale > 0);
                Assert.Zero(sink.Last);
            }
            finally
            {
                Time.timeScale = scale;
                wheel.Dispose();
                Object.Destroy(root);
            }
        }
    }
}
#endif
