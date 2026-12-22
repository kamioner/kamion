using System.Collections;
using Game.Gameplay;
using NUnit.Framework;
using TruckSim.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    /// <summary>Audio-layers pass: parameter mapping (pure maths) and wiring in the driving lab.</summary>
    public sealed class AudioLayersTests
    {
        [Test]
        public void UnderpassBusTracksRoadAboveListener()
        {
            var root = new GameObject("Truck");
            var deck = new GameObject("Deck");
            var ear = new GameObject("Ear");
            try
            {
                ear.AddComponent<AudioListener>();
                var origin = Vector3.up * 1000f; // Keep probe rays clear of the loaded scene.
                ear.transform.position = origin;
                deck.transform.position = origin + Vector3.up * 6f;
                deck.AddComponent<BoxCollider>();
                deck.AddComponent<Game.Vehicle.Runtime.GroundSurface>();
                Physics.SyncTransforms();
                var truck = root.AddComponent<TruckAudioController>();
                truck.rig = root.AddComponent<Game.Cameras.CameraRig>();
                truck.rig.cam = ear.AddComponent<Camera>();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic;
                truck.GetType().GetField("m_Ambient", flags).SetValue(truck, root.AddComponent<AmbientAudio>());
                truck.GetType().GetMethod("UpdateCabBus", flags).Invoke(truck, null);
                var mix = ear.GetComponent<UnderpassMix>();
                Assert.IsNotNull(mix);
                mix.Refresh();
                Assert.AreEqual(UnderpassMix.MaxWet, mix.TargetWet);
                ear.transform.position = origin + Vector3.up * 8f;
                mix.Refresh();
                Assert.Zero(mix.TargetWet);
                ear.transform.position = origin + Vector3.right * 5f;
                mix.Refresh();
                Assert.Zero(mix.TargetWet);
            }
            finally
            {
                Object.DestroyImmediate(ear);
                Object.DestroyImmediate(deck);
                Object.DestroyImmediate(root);
            }
        }

        [TestCase(typeof(EngineAudio), "MakeSource")]
        [TestCase(typeof(TruckAudioController), "Source")]
        public void OneShotVolume(System.Type type, string factory)
        {
            var root = new GameObject("Audio probe");
            var clip = AudioClip.Create("probe", 4800, 1, 48000, false);
            try
            {
                var owner = root.AddComponent(type);
                var method = type.GetMethod(factory, System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic);
                AudioSource Create(bool loop) => (AudioSource)method.Invoke(owner, type == typeof(EngineAudio)
                    ? new object[] { "probe", null, loop, 0f }
                    : new object[] { "probe", null, loop, Vector3.zero, 64 });
                Assert.AreEqual(0f, Create(true).volume);
                var source = Create(false);
                source.PlayOneShot(clip, 0.55f);
                Debug.Log($"{type.Name} one-shot volume={source.volume}, scale=0.55");
                Assert.AreEqual(1f, source.volume);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void Squeal_IsSilentBelowOnsetAndFullWellAboveIt()
        {
            // ADR 0145: onset 1.3, full 2.0 (combined slip, normalised), and only at speed (5 -> 9 m/s)
            Assert.AreEqual(0f, LayerMath.SquealGain(0.8f, 15f), 1e-6f);
            Assert.AreEqual(0f, LayerMath.SquealGain(1.3f, 15f), 1e-6f);
            Assert.AreEqual(1f, LayerMath.SquealGain(2.1f, 15f), 1e-6f);
            Assert.Greater(LayerMath.SquealGain(1.65f, 15f), 0.2f);
            Assert.Less(LayerMath.SquealGain(1.65f, 15f), 0.9f);
            Assert.AreEqual(0f, LayerMath.SquealGain(3f, 4.0f), 1e-6f, "slow slides are scrub, not squeal");
            Assert.AreEqual(0f, LayerMath.SquealGain(2f, 1.0f), 1e-6f, "no squeal when (almost) stationary");
        }

        [Test]
        public void CombinedSlip_IsOneAtTheReferenceSlips()
        {
            Assert.AreEqual(1f, LayerMath.CombinedSlip(LayerMath.KappaRef, 0f), 1e-5f);
            Assert.AreEqual(1f, LayerMath.CombinedSlip(0f, LayerMath.AlphaRef), 1e-5f);
            Assert.AreEqual(Mathf.Sqrt(2f), LayerMath.CombinedSlip(LayerMath.KappaRef, LayerMath.AlphaRef), 1e-5f);
        }

        [Test]
        public void SurfaceTables_CoverEverySurfaceKind()
        {
            Assert.AreEqual(LayerMath.SurfaceCount, LayerMath.SurfaceLevel.Length);
            Assert.AreEqual(LayerMath.SurfaceCount, LayerMath.SurfaceSpeedExp.Length);
            Assert.AreEqual(LayerMath.SurfaceCount, LayerMath.SurfaceSquealable.Length);
            Assert.AreEqual(LayerMath.SurfaceCount, System.Enum.GetValues(typeof(Game.Vehicle.Runtime.SurfaceKind)).Length,
                "SurfaceKind changed: extend the tyre loops");
            Assert.Greater(LayerMath.TyreGain(5f, 3, 1f), LayerMath.TyreGain(5f, 0, 1f), "cobbles are louder than asphalt at crawling speed");
            Assert.AreEqual(0f, LayerMath.TyreGain(0f, 0, 1f), 1e-6f);
        }

        [Test]
        public void Pitch_RisesWithSpeedAndRpm()
        {
            Assert.Less(LayerMath.RetarderPitch(5f), LayerMath.RetarderPitch(20f));
            Assert.Less(LayerMath.TyrePitch(5f), LayerMath.TyrePitch(20f));
            Assert.Less(LayerMath.CompressorPitch(700f), LayerMath.CompressorPitch(1500f));
            Assert.AreEqual(0f, LayerMath.RetarderGain(0f, 1f), 1e-6f);
            Assert.AreEqual(1f, LayerMath.RetarderGain(1f, 1f), 1e-6f);
        }

        [Test]
        public void IndicatorClock_TicksAndTocksAtNinetyPerMinute()
        {
            var c = new IndicatorClock();
            int ticks = 0, tocks = 0, first = 0;
            const float dt = 1f / 60f;
            for (int i = 0; i < 600; i++) // 10 s
            {
                int ev = c.Advance(dt, true);
                if (ev != 0 && first == 0) first = ev;
                if (ev == 1) ticks++; else if (ev == 2) tocks++;
            }
            Assert.AreEqual(1, first, "first contact closes immediately");
            Assert.That(ticks, Is.InRange(14, 16), "10 s at 90 flashes/min");
            Assert.That(tocks, Is.InRange(14, 16));
            Assert.AreEqual(0, c.Advance(dt, false));
            Assert.AreEqual(1, c.Advance(dt, true), "re-arming after the lever is released");
        }

        [UnityTest]
        public IEnumerator DrivingLab_HasTheAudioLayers()
        {
            Physics.simulationMode = SimulationMode.FixedUpdate;
            SceneManager.LoadScene(DrivingLabLayout.SceneName, LoadSceneMode.Single);
            yield return null;
            for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
            var lib = VehicleAudioLibrary.LoadDefault();
            if (lib == null) { Assert.Ignore("VehicleAudioLibrary not generated"); yield break; }
            var audio = Object.FindAnyObjectByType<TruckAudioController>();
            Assert.IsNotNull(audio);
            Assert.AreEqual(LayerMath.SurfaceCount, lib.tyreSurface.Length);
            for (int i = 0; i < lib.tyreSurface.Length; i++)
            {
                Assert.IsTrue(lib.tyreSurface[i].IsValid, "tyre loop " + i + " missing (re-run render_all.py + import)");
                Assert.IsNotNull(lib.tyreSurface[i].cab, "tyre cab loop " + i);
            }
            Assert.IsTrue(lib.tyreSqueal.IsValid && lib.retarder.IsValid && lib.compressor.IsValid && lib.ambientBed.IsValid && lib.forklift.IsValid);
            Assert.IsTrue(lib.indicatorTick.IsValid && lib.indicatorTock.IsValid && lib.crowCaw.IsValid);
            Assert.IsNotNull(lib.parkingBrakeRelease);
            Assert.IsNotNull(lib.airBrakeReleaseCab);
            Assert.IsTrue(audio.AmbientReady, "ambient bed not started");
            float sum = 0f;
            for (int i = 0; i < LayerMath.SurfaceCount; i++) sum += audio.SurfaceWeight(i);
            Assert.AreEqual(1f, sum, 0.02f, "surface weights must sum to 1 when the truck stands on the ground");
            Assert.AreEqual(0f, audio.SquealLevel, 0.01f, "parked truck must not squeal");
            Assert.AreEqual(0f, audio.ScrubLevel, 0.01f, "parked truck must not scrub");
            Assert.IsTrue(lib.tyreScrub.IsValid, "procedural scrub placeholder (ADR 0145) missing (re-run render_all.py + import)");
            Debug.Log($"[TEST] audio layers: surface weights sum {sum:F3}, ambient {audio.AmbientReady}, surface 0 weight {audio.SurfaceWeight(0):F2}");
        }
    }
}
