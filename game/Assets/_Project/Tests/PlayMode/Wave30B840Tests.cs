using System.Collections.Generic;
using System.Reflection;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using TruckSim.Audio;
using UnityEngine;

namespace Game.Tests
{
    public sealed class Wave30B840Tests
    {
        [TestCase(10)]
        [TestCase(20)]
        public void JointOncePerAxle(int speed)
        {
            var tractor = new GameObject("B840");
            var rear = new GameObject("B840 trailer");
            var lib = ScriptableObject.CreateInstance<VehicleAudioLibrary>();
            var clip = AudioClip.Create("joint", 480, 1, 48000, false);
            try
            {
                var body = tractor.AddComponent<VehicleBody>();
                body.Initialize(VehicleDataAsset.LoadDefault());
                var trailer = rear.AddComponent<TrailerBody>();
                trailer.Initialize(body.Data, CargoPreset.Gross40t, body.Model.MassProps.Mass);
                body.ConnectTrailer(trailer, true);
                var audio = tractor.AddComponent<TruckAudioController>();
                audio.vehicle = body;
                lib.elSuspBump = new VehicleAudioLibrary.PerspectivePair { ext = clip, cab = clip };
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(TruckAudioController);
                type.GetField("m_Lib", flags).SetValue(audio, lib);
                type.GetField("m_El", flags).SetValue(audio, true);
                type.GetField("m_OneShot", flags).SetValue(audio, tractor.AddComponent<AudioSource>());
                var fixedStep = type.GetMethod("FixedUpdate", flags);
                var cues = type.GetMethod("UpdateCues", flags);
                // WORKING_VALUE: synthetic axle offsets (m), speed (m/s), duplicate one tick later.
                float[] offsets = { 0, 3.6f, 10, 11.4f, 12.8f };
                var front = body.Model.Wheels;
                var back = trailer.Model.Wheels;
                Assert.AreEqual(4, front.Length);
                Assert.AreEqual(6, back.Length);
                float dt = Time.fixedDeltaTime;
                int length = Mathf.RoundToInt(16 / (speed * dt));
                var contacts = new List<int>();
                var impulses = new List<int>();
                for (int tick = 0; tick < length * 3; tick++)
                {
                    bool reverse = tick / length == 1;
                    int step = reverse ? length - tick % length : tick % length;
                    for (int axle = 0; axle < offsets.Length; axle++)
                    {
                        int hit = Mathf.RoundToInt((1 + offsets[axle]) / (speed * dt));
                        int age = reverse ? hit - step : step - hit;
                        if (age == 0) contacts.Add(tick);
                        var wheels = axle < 2 ? front : back;
                        int left = (axle < 2 ? axle : axle - 2) * 2;
                        for (int side = left; side <= left + 1; side++)
                        {
                            wheels[side].Contact = true;
                            wheels[side].CompressionRate = age == 0 || age == 1 ? 2 * audio.bumpRateThreshold : 0;
                        }
                    }
                    int before = audio.BumpEvents;
                    fixedStep?.Invoke(audio, null);
                    cues.Invoke(audio, new object[] { body.Model, (float)speed, dt });
                    for (int i = before; i < audio.BumpEvents; i++) impulses.Add(tick);
                }
                Debug.Log($"B840 speed={speed} dt={dt} T1,T2,N1,N2,N3 / reverse / repeat contacts={string.Join(",", contacts)} impulses={string.Join(",", impulses)}");
                CollectionAssert.AreEqual(contacts, impulses);
                Assert.AreSame(clip, audio.LastOneShot);
            }
            finally
            {
                Object.DestroyImmediate(tractor);
                Object.DestroyImmediate(rear);
                Object.DestroyImmediate(lib);
                Object.DestroyImmediate(clip);
            }
        }
    }
}
