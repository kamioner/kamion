using Game.Cameras;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // All trace inputs and timing are synthetic WORKING_VALUE.
    public class Wave19RainLayersTests
    {
        GameObject truck;
        TruckAudioController audio;
        float wet, ambient, duck;

        [SetUp]
        public void SetUp()
        {
            wet = RoadWetness.Value;
            ambient = AudioMixLevels.Ambient;
            duck = AudioMixLevels.VoiceDuck01;
            AudioMixLevels.Set(AudioMixLevels.Master, AudioMixLevels.Engine, 1f, AudioMixLevels.Ui);
            AudioMixLevels.SetVoiceDuck(0f);
            truck = new GameObject("Rain test");
            audio = truck.AddComponent<TruckAudioController>();
        }

        [TearDown]
        public void TearDown()
        {
            RoadWetness.Set(wet);
            AudioMixLevels.Set(AudioMixLevels.Master, AudioMixLevels.Engine, ambient, AudioMixLevels.Ui);
            AudioMixLevels.SetVoiceDuck(duck);
            Object.DestroyImmediate(truck);
        }

        AudioSource Source(string name) => truck.transform.Find(name)?.GetComponent<AudioSource>();

        [Test]
        public void StopDriveChangeCameraAndDry()
        {
            const float dt = 0.05f;
            AudioSource roof = null, spray = null;
            TestContext.WriteLine("end_ms,speed_ms,rain,wet,camera,cab_blend,roof,spray");
            for (int i = 0; i < 36; i++)
            {
                float speed = i < 6 ? 0f : 20f;
                audio.rainfall = i < 18 ? 1f : 0f;
                RoadWetness.Set(Mathf.Clamp01((30 - i) / 5f));
                var camera = i >= 11 && i < 23 ? CameraMode.Chase : CameraMode.Cab;
                audio.StepPerspectiveAndRain(speed, camera, dt);
                var r = Source("RainRoof");
                var s = Source("TyreSpray");
                if (i == 0) roof = r;
                if (i == 6) spray = s;
                Assert.AreSame(roof, r);
                Assert.AreSame(spray, s);
                float tyres = s == null ? 0f : s.volume;
                TestContext.WriteLine(System.FormattableString.Invariant(
                    $"{(i+1)*50},{speed},{audio.rainfall},{RoadWetness.Value},{camera},{audio.InteriorBlend:R},{r.volume:R},{tyres:R}"));
                if (i < 6) Assert.That(tyres, Is.Zero);
                if (i < 18) Assert.That(r.volume, Is.Positive);
                if (i >= 21) Assert.That(r.volume, Is.Zero);
                if (i >= 6 && i < 30) Assert.That(tyres, Is.Positive);
                if (i >= 31) Assert.That(tyres, Is.Zero);
                if (i >= 10 && i < 18)
                {
                    Assert.That(r.volume, Is.EqualTo(Mathf.Lerp(0.08f, 0.24f, audio.InteriorBlend)).Within(1e-5f));
                    Assert.That(tyres, Is.EqualTo(0.8f * audio.roadVolume *
                        Mathf.Lerp(0.45f, 0.18f, audio.InteriorBlend)).Within(1e-5f));
                }
            }
            Assert.That(truck.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(2));
            Assert.AreNotSame(roof.clip, spray.clip);
            Assert.IsTrue(roof.loop && spray.loop);
        }

        [Test]
        public void ReverseOnWetRoadPauseThenStop()
        {
            RoadWetness.Set(1f);
            audio.StepPerspectiveAndRain(-10f, CameraMode.Cab, 1f);
            var spray = Source("TyreSpray");
            Assert.IsNull(Source("RainRoof"));
            float gain = spray.volume;
            Assert.That(gain, Is.Positive);
            audio.StepPerspectiveAndRain(0f, CameraMode.Chase, 0f);
            Assert.AreEqual(gain, spray.volume);
            audio.StepPerspectiveAndRain(0f, CameraMode.Chase, 1f);
            Assert.That(spray.volume, Is.Zero);
        }
    }
}
