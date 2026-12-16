using System.Collections;
using System.Linq;
using Game.Cameras;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using TruckSim.Audio;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Wave29B841Tests
    {
        // WORKING_VALUE: synthetic input, capture interval, pause schedule and tolerance.
        [UnityTest]
        public IEnumerator TwoCameraChangesDuringPausedWetCoast()
        {
            const float step = 0.025f, eps = 1e-5f;
            float scale = Time.timeScale, capture = Time.captureDeltaTime;
            float wet = RoadWetness.Value, gain = AudioMixLevels.Ambient, duck = AudioMixLevels.VoiceDuck01;
            var random = Random.state;
            var root = new GameObject("B841 isolated audio");
            var lib = ScriptableObject.CreateInstance<VehicleAudioLibrary>();
            var clip = AudioClip.Create("B841 bed", 4800, 1, 48000, false);
            try
            {
                Time.captureDeltaTime = step;
                Time.timeScale = 1f;
                RoadWetness.Set(1f);
                AudioMixLevels.Set(AudioMixLevels.Master, AudioMixLevels.Engine, 1f, AudioMixLevels.Ui);
                AudioMixLevels.SetVoiceDuck(0f);
                var truck = root.AddComponent<TruckAudioController>();
                truck.enabled = false; // drive the actual weather step once per frame
                var samples = new float[clip.samples];
                for (int i = 0; i < samples.Length; i++)
                    samples[i] = 0.1f * Mathf.Sin(2f * Mathf.PI * i / 120f);
                clip.SetData(samples, 0);
                lib.ambientBed.ext = clip;
                var ambient = root.AddComponent<AmbientAudio>();
                ambient.Configure(lib);
                var level = typeof(AmbientAudio).GetField("m_Level",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.NotNull(level);
                var control = new SprayTail();
                AudioSource original = null;
                float elapsed = 0f, bed = 0f, expected = 0f;
                TestContext.WriteLine("B841,frame,sim_s,dt,camera,blend,pre_mix,control,bed,bed_control,active,playing");
                for (int frame = 0; frame < 30; frame++)
                {
                    bool paused = (frame >= 14 && frame < 17) || (frame >= 20 && frame < 23);
                    Time.timeScale = paused ? 0f : 1f;
                    var camera = frame >= 15 && frame < 21 ? CameraMode.Chase : CameraMode.Cab;
                    float speed = frame < 12 ? 25f : 0f;
                    ambient.Interior = camera == CameraMode.Cab ? 1f : 0f;
                    ambient.zoneLevel = speed > 0f ? 1f : 0f;
                    yield return null;

                    float dt = Time.deltaTime;
                    Assert.That(dt, Is.EqualTo(paused ? 0f : step).Within(eps));
                    truck.StepPerspectiveAndRain(speed, camera, dt);
                    if (!paused)
                    {
                        elapsed += step;
                        expected = control.Advance(speed / 25f, 1f, step);
                        bed = LayerMath.ExponentialStep(bed, ambient.zoneLevel, step, 2f, 2f);
                    }
                    var sources = root.GetComponentsInChildren<AudioSource>(true)
                        .Where(s => s.name == "TyreSpray" || (s.clip && s.clip.name == "TyreSpray")).ToArray();
                    Assert.AreEqual(1, sources.Length);
                    var spray = sources[0];
                    if (frame == 0) original = spray;
                    Assert.AreSame(original, spray);
                    int active = sources.Count(s => s.isActiveAndEnabled && s.loop && s.clip);
                    float blend = truck.InteriorBlend;
                    float preMix = spray.volume / (truck.roadVolume * Mathf.Lerp(0.45f, 0.18f, blend));
                    float actualBed = (float)level.GetValue(ambient);
                    TestContext.WriteLine(System.FormattableString.Invariant(
                        $"B841,{frame},{elapsed:R},{dt:R},{camera},{blend:R},{preMix:R},{expected:R},{actualBed:R},{bed:R},{active},{spray.isPlaying}"));
                    Assert.AreEqual(1, active);
                    Assert.That(preMix, Is.EqualTo(expected).Within(eps));
                    Assert.That(actualBed, Is.EqualTo(bed).Within(eps));
                    if (paused) Assert.That(expected, Is.InRange(eps, 1f - eps));
                    if (frame == 17) Assert.Less(blend, 1f);
                    if (frame == 25) Assert.AreEqual(1f, blend, eps);
                }
                Assert.That(expected, Is.Zero.Within(eps));
            }
            finally
            {
                Time.timeScale = scale;
                Time.captureDeltaTime = capture;
                Random.state = random;
                RoadWetness.Set(wet);
                AudioMixLevels.Set(AudioMixLevels.Master, AudioMixLevels.Engine, gain, AudioMixLevels.Ui);
                AudioMixLevels.SetVoiceDuck(duck);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(lib);
                Object.DestroyImmediate(clip);
            }
        }
    }
}

