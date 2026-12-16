using System.Collections;
using System.IO;
using System.Text;
using Game.Cameras;
using Game.Gameplay;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using TruckSim.Audio;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Wave28B813Tests
    {
        // WORKING_VALUE: synthetic span, listener path, timing and tolerance.
        [UnityTest]
        public IEnumerator CameraRoundTripPreservesUnderpassAndBusGains()
        {
            var root = new GameObject("B813");
            try
            {
                var body = root.AddComponent<VehicleBody>();
                body.Initialize(VehicleDataAsset.LoadDefault());
                body.enabled = false;
                var audio = root.AddComponent<TruckAudioController>();
                audio.vehicle = body;
                var ear = new GameObject("Listener").AddComponent<AudioListener>();
                ear.transform.SetParent(root.transform, false);
                var rig = audio.rig = ear.gameObject.AddComponent<CameraRig>();
                rig.enabled = false; // state stub only
                rig.cam = ear.gameObject.AddComponent<Camera>();
                rig.cam.enabled = false;
                rig.mode = CameraMode.Cab;
                var span = new GameObject("Span").transform;
                span.SetParent(root.transform, false);
                span.localScale = new Vector3(20, 6, 10);
                yield return null; // Start loads the existing vehicle library
                audio.enabled = false;
                Assert.IsTrue(audio.AmbientReady);
                const float dt = 0.05f;
                audio.AudioStep(dt);
                var bus = ear.GetComponent<CabinBusFilter>();
                Assert.IsNotNull(bus);
                var ambient = audio.Ambient;
                var spans = new[] { span };
                var mix = ambient.BindUnderpasses(ear, spans);
                var csv = new StringBuilder("pass,x,mode,interior,listener_gain,ambient_gain,wet_target\n");
                var control = new (float gain, float ambient, float wet)[25];
                Assert.AreNotEqual(1f, audio.CabBusGain);
                for (int pass = 0; pass < 3; pass++)
                {
                    Assert.AreSame(mix, ambient.BindUnderpasses(ear, spans));
                    for (int x = -12; x <= 12; x++)
                    {
                        bool outside = pass != 0 && x >= -5 && x < 1;
                        rig.mode = outside ? CameraMode.Chase : CameraMode.Cab;
                        ear.transform.localPosition = Vector3.right * x;
                        audio.AudioStep(dt);
                        mix.Refresh();
                        float gain = bus.Target, channel = ambient.ChannelGain, wet = mix.TargetWet;
                        csv.AppendLine(System.FormattableString.Invariant(
                            $"{pass},{x},{rig.mode},{ambient.Interior:R},{gain:R},{channel:R},{wet:R}"));
                        if (pass == 0) control[x + 12] = (gain, channel, wet);
                        var expected = control[x + 12];
                        Assert.AreEqual(expected.wet, wet);
                        Assert.AreEqual(expected.ambient, channel);
                        Assert.AreEqual(audio.InteriorBlend, ambient.Interior);
                        if (Mathf.Abs(x) <= 6) Assert.AreEqual(UnderpassMix.MaxWet, wet);
                        if (Mathf.Abs(x) >= 10) Assert.AreEqual(0f, wet);
                        if (outside && x >= -2) Assert.AreEqual(1f, gain, 1e-5f);
                        if (pass == 0 || x < -5 || x >= 4)
                        {
                            Assert.AreEqual(audio.CabBusGain, gain, 1e-5f);
                            Assert.AreEqual(expected.gain, gain, 1e-5f);
                        }
                    }
                    Assert.AreSame(bus, ear.GetComponent<CabinBusFilter>());
                    Assert.AreEqual(1, ear.GetComponents<CabinBusFilter>().Length);
                    Assert.AreEqual(1, ear.GetComponents<UnderpassMix>().Length);
                }
                string dir = System.Environment.GetEnvironmentVariable("B813_EVIDENCE");
                if (!string.IsNullOrEmpty(dir)) File.WriteAllText(Path.Combine(dir, "trace.csv"), csv.ToString());
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
