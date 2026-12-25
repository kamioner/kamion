using System.Collections.Generic;
using Game.Vehicle.Physics;
using NUnit.Framework;
using TruckSim.Audio;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Wave30B812Tests
    {
        [TestCase(6)]
        [TestCase(4)]
        public void RpmAndLoadDrop_KeepAllFourRequestedLayers(int pool)
        {
            var root = new GameObject("engine-layers");
            var bank = ScriptableObject.CreateInstance<EngineSoundBank>();
            bank.rpmPoints = new[] { 1100f, 1200f, 1300f };
            bank.loadPoints = new[] { 0f, 0.4f, 1f };
            bank.clips = new AudioClip[9];
            bank.clipRpmExact = new float[9];
            bank.clipCycles = new int[9];
            try
            {
                for (int i = 0; i < 9; i++)
                {
                    bank.clips[i] = AudioClip.Create("layer" + i, 4800, 1, 48000, false);
                    bank.clipRpmExact[i] = bank.rpmPoints[i % 3];
                    bank.clipCycles[i] = 1;
                }
                var grid = new EngineLayerGrid(bank, root.transform, pool, null, 1u, "test");
                // With four voices, also force reuse of the outgoing phase reference.
                grid.Tick(pool == 4 ? 1260f : 1250f, 0.5f, 1f, 0.1f);
                grid.Tick(1110f, 0.1f, 1f, 0.1f);
                var gains = new float[9];
                foreach (var src in root.GetComponentsInChildren<AudioSource>())
                    if (src.clip != null) gains[System.Array.IndexOf(bank.clips, src.clip)] += src.volume;
                TestContext.WriteLine($"pool={pool} active={grid.ActiveVoices} off1100={gains[0]} off1200={gains[1]} mid1100={gains[3]} mid1200={gains[4]}");
                Assert.AreEqual(4, grid.ActiveVoices);
                foreach (var i in new[] { 0, 1, 3, 4 }) Assert.Greater(gains[i], 0f, "layer " + i);
            }
            finally
            {
                Object.DestroyImmediate(root);
                foreach (var clip in bank.clips) Object.DestroyImmediate(clip);
                Object.DestroyImmediate(bank);
            }
        }

        [Test]
        public void TorqueCutAndReturn_ComparedWithSteadyDrive()
        {
            var control = Replay(false, false);
            var shift = Replay(true, false);
            var cancel = Replay(true, true);

            Assert.That(control.events, Is.Empty);
            CollectionAssert.AreEqual(new[] { DrivelineSfx.AmtDisengage, DrivelineSfx.AmtEngage,
                DrivelineSfx.AmtClutchClosed }, shift.events);
            Assert.That(control.gain[3], Is.Positive);
            Assert.That(shift.gain[0], Is.EqualTo(control.gain[0]));
            Assert.That(shift.gain[1], Is.InRange(0.01f, control.gain[1] - 0.01f));
            Assert.That(shift.gain[3], Is.LessThan(control.gain[3] * 0.05f));
            Assert.That(shift.gain[4], Is.GreaterThan(shift.gain[3]));
            Assert.That(shift.gain[6], Is.EqualTo(control.gain[6]).Within(0.01f));
            CollectionAssert.AreEqual(new[] { DrivelineSfx.AmtDisengage, DrivelineSfx.AmtEngage }, cancel.events);
        }

        // WORKING_VALUE: synthetic telemetry at 20 m/s (speed is invariant and neither API consumes it).
        // Each row lasts 100 ms. Selecting N during engagement opens the clutch and enters Idle.
        static (float[] gain, List<int> events) Replay(bool shifting, bool cancel)
        {
            var phases = new[] { AmtState.Drive, AmtState.ShiftTorqueRamp, AmtState.ShiftNeutral,
                AmtState.ShiftSync, AmtState.ShiftEngage, AmtState.Drive, AmtState.Drive };
            var loads = new[] { 1f, 0.5f, 0f, 0f, 0.5f, 1f, 1f };
            var gains = new float[phases.Length];
            var events = new List<int>();
            var detector = new DrivelineSfx();
            var root = new GameObject("B812");
            var bank = ScriptableObject.CreateInstance<EngineSoundBank>();
            bank.rpmPoints = new[] { 1200f };
            bank.loadPoints = new[] { 0f, 1f };
            bank.clipRpmExact = new[] { 1200f, 1200f };
            bank.clipCycles = new[] { 1, 1 };
            bank.clips = new[] { AudioClip.Create("off", 4800, 1, 48000, false),
                AudioClip.Create("on", 4800, 1, 48000, false) };
            try
            {
                var grid = new EngineLayerGrid(bank, root.transform, 4, null, 1, "B812");
                var voices = root.GetComponentsInChildren<AudioSource>();
                for (int i = 0; i < phases.Length; i++)
                {
                    var phase = !shifting ? AmtState.Drive : cancel && i >= 5 ? AmtState.Idle : phases[i];
                    float load = !shifting ? 1f : cancel && i >= 5 ? 0f : loads[i];
                    int start = events.Count;
                    for (int tick = 0; tick < 5; tick++)
                    {
                        grid.Tick(bank.rpmPoints[0], load, 1f, 0.02f);
                        int flags = detector.Step((int)phase, 0f, false);
                        if (flags != 0) events.Add(flags);
                    }
                    foreach (var voice in voices)
                        if (voice.clip == bank.clips[1]) gains[i] += voice.volume;
                    Debug.Log($"B812 WORKING_VALUE shift={shifting} cancel={cancel} ms={(i+1)*100} " +
                        $"m/s=20 rpm=1200 {phase} load={load} on={gains[i]:F5} flags={string.Join(",", events.GetRange(start, events.Count-start))}");
                }
                return (gains, events);
            }
            finally
            {
                Object.DestroyImmediate(root);
                foreach (var clip in bank.clips) Object.DestroyImmediate(clip);
                Object.DestroyImmediate(bank);
            }
        }
    }
}
