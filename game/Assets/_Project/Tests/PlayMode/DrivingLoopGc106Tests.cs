using System;
using System.Collections;
using System.Reflection;
using Game.Cameras;
using Game.Core;
using Game.Gameplay;
using NUnit.Framework;
using TruckSim.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class DrivingLoopGc106Tests
    {
        const int Frames = 300;

        static Action BindCallback(MonoBehaviour component, string name)
        {
            var callback = component.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(callback);
            return (Action)Delegate.CreateDelegate(typeof(Action), component, callback);
        }

        [TestCase(CameraMode.Cab)]
        [TestCase(CameraMode.Chase)]
        [TestCase(CameraMode.Orbit)]
        public void CameraRig_MovingTarget_ZeroGcAlloc(CameraMode mode)
        {
            var target = new GameObject("Camera GC target");
            var view = new GameObject("Camera GC view");
            string savedPoseLog = CameraRig.PoseLogPath;
            try
            {
                CameraRig.PoseLogPath = null;
                var body = target.AddComponent<Rigidbody>();
                body.useGravity = false;
                var camera = view.AddComponent<Camera>();
                camera.enabled = false;
                camera.aspect = 16f / 9f;
                var rig = view.AddComponent<CameraRig>();
                rig.cam = camera;
                rig.target = target.transform;
                rig.targetBody = body;
                rig.SetMode(mode);

                var fixedUpdate = BindCallback(rig, "FixedUpdate");
                var lateUpdate = BindCallback(rig, "LateUpdate");
                Action frames = () =>
                {
                    for (int i = 0; i < Frames; i++)
                    {
                        float lateral = (i & 1) == 0 ? 1f : -1f;
                        rig.target.position += new Vector3(lateral * 0.02f, 0f, 0.12f);
                        body.linearVelocity = new Vector3(lateral, 0f, 12f);
                        fixedUpdate();
                        rig.AddLookDelta(new Vector2(lateral * 2f, 0f));
                        lateUpdate();
                    }
                };

                frames();
                Vector3 warmPosition = camera.transform.position;
                GcAllocCounter.AssertZero(frames, message: $"300 moving-target camera updates ({mode})");
                Assert.That(rig.speedKmh, Is.EqualTo(43.2f).Within(0.01f));
                Assert.That(camera.transform.position.z, Is.GreaterThan(warmPosition.z));
                Assert.That(camera.nearClipPlane, Is.EqualTo(mode == CameraMode.Cab ? 0.05f : 0.3f));
            }
            finally
            {
                CameraRig.PoseLogPath = savedPoseLog;
                Object.Destroy(view);
                Object.Destroy(target);
            }
        }

        [UnityTest]
        public IEnumerator DrivingLab_ProceduralAudioUpdates_ZeroGcAlloc()
        {
            var library = VehicleAudioLibrary.LoadDefault();
            if (library == null) Assert.Ignore("Generate and import VehicleAudioLibrary to measure audio");
            Assert.IsTrue(library.indicatorTick.IsValid && library.indicatorTock.IsValid, "Import the procedural indicator clips");

            var savedSimulation = Physics.simulationMode;
            int savedSource = AudioPreferences.EngineSource;
            bool savedHorn = AudioCues.HornHeld;
            CameraRig rig = null;
            CameraMode savedMode = CameraMode.Cab;
            try
            {
                Physics.simulationMode = SimulationMode.FixedUpdate;
                AudioPreferences.EngineSource = AudioPreferences.EngineProcedural;
                AudioCues.HornHeld = false;
                SceneManager.LoadScene(DrivingLabLayout.SceneName, LoadSceneMode.Single);
                yield return null;
                var fixedFrame = new WaitForFixedUpdate();
                for (int i = 0; i < 60; i++) yield return fixedFrame;

                var audio = Object.FindAnyObjectByType<TruckAudioController>();
                Assert.IsNotNull(audio);
                Assert.IsTrue(audio.isActiveAndEnabled && audio.HasAudio && audio.vehicle.Initialized);
                Assert.That(audio.EngineSource, Is.EqualTo(EngineSoundSource.Procedural));
                Assert.That(audio.Engine.ActiveEngineVoices, Is.GreaterThan(0));
                Assert.IsTrue(audio.AmbientReady, "Import the procedural ambient bed");
                rig = audio.rig;
                Assert.IsNotNull(rig);
                savedMode = rig.mode;

                var engineUpdate = BindCallback(audio.Engine, "Update");
                var ambientUpdate = BindCallback(audio.Ambient, "Update");
                Action frames = () =>
                {
                    rig.SetMode(CameraMode.Cab);
                    for (int i = 0; i < Frames; i++)
                    {
                        if (i == Frames / 2) rig.SetMode(CameraMode.Chase);
                        if (i == Frames - 1) audio.OnFlasherEdge(-1);
                        audio.AudioStep(1f / 60f);
                        engineUpdate();
                        ambientUpdate();
                    }
                };

                frames();
                rig.SetMode(CameraMode.Cab);
                for (int i = 0; i < 10; i++) audio.AudioStep(1f / 60f);
                Assert.That(audio.InteriorBlend, Is.EqualTo(1f));
                audio.OnFlasherEdge(1);
                audio.AudioStep(1f / 60f);
                Assert.AreSame(library.indicatorTick.cab ?? library.indicatorTick.ext, audio.LastOneShot);

                GcAllocCounter.AssertZero(frames, message: "300 procedural controller, engine and ambient updates");
                Assert.That(audio.InteriorBlend, Is.Zero);
                Assert.That(audio.Ambient.Interior, Is.Zero);
                Assert.AreSame(library.indicatorTock.ext, audio.LastOneShot);
            }
            finally
            {
                if (rig != null) rig.SetMode(savedMode);
                AudioCues.HornHeld = savedHorn;
                AudioPreferences.EngineSource = savedSource;
                Physics.simulationMode = savedSimulation;
            }
        }
    }
}
