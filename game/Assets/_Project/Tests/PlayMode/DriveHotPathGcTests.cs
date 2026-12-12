using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Cameras;
using Game.Controls;
using Game.Gameplay;
using Game.Vehicle.Physics;
using Game.Core;
using Game.Rendering;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    public sealed class DriveHotPathGcTests
    {
        const int FrameSteps = 500;

        static Action Callback(MonoBehaviour component, string name)
        {
            var method = component.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, name);
            return (Action)Delegate.CreateDelegate(typeof(Action), component, method);
        }

        [UnityTest]
        public IEnumerator MovingCombination_CabChaseCab_SteadyStepsZeroGc()
        {
            const float dt = 0.01f;
            var previous = Physics.simulationMode;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var view = new GameObject("GC camera");
            VehicleBody truck = null;
            TrailerBody trailer = null;
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                var origin = Vector3.down * 600f;
                ground.transform.position = origin + Vector3.down * 0.5f;
                ground.transform.localScale = new Vector3(900, 1, 900);
                ground.AddComponent<GroundSurface>().kind = SurfaceKind.DryAsphalt;
                Physics.SyncTransforms();
                var data = VehicleDataAsset.LoadDefault();
                var mats = GrayboxMaterials.CreateRuntime();
                truck = GrayboxTractorBuilder.Build(data, null, mats);
                trailer = GrayboxTrailerBuilder.Build(data, null, mats);
                truck.ResetPose(origin, Quaternion.identity);
                trailer.Initialize(truck.Data, CargoPreset.Gross40t, truck.Model.MassProps.Mass);
                truck.ConnectTrailer(trailer, true);
                CombinationPlacement.Tractor(truck.Model, origin, Quaternion.identity, out var p, out var q);
                truck.SetPose(p, q);
                CombinationPlacement.Coupled(truck.Model, p, q, trailer.Model, 0f, out var tp, out var tq);
                trailer.SetPose(tp, tq);
                truck.Model.InitParking(false);
                truck.Input = new DriverInput { Selector = GearSelector.Drive };
                truck.SetMoving(30f / 3.6f, 0);
                Physics.SyncTransforms();

                var rig = view.AddComponent<CameraRig>();
                rig.cam = view.AddComponent<Camera>();
                rig.cam.enabled = false;
                rig.target = truck.transform;
                rig.targetBody = truck.Body;
                rig.SetCombination(true);
                var audio = truck.gameObject.AddComponent<TruckAudioController>();
                audio.vehicle = truck;
                audio.rig = rig;
                yield return null; // Start creates the engine and loops.
                Assert.IsTrue(audio.HasAudio, "VehicleAudioLibrary required for B-106");
                var engine = audio.Engine;
                var engineUpdate = Callback(engine, "Update");
                var cameraStep = Callback(rig, "LateUpdate");
                var visuals = truck.GetComponent<VehicleVisuals>();
                Action physicsStep = () =>
                {
                    truck.Input.Throttle = Mathf.Clamp01((30f - (float)truck.SpeedKmh) * 0.15f);
                    truck.Tick(dt);
                    Physics.Simulate(dt);
                    visuals.Capture(dt);
                };
                Action audioStep = () => { audio.AudioStep(dt); engineUpdate(); };
                int control = GcAllocCounter.Count(() => GC.KeepAlive(new byte[64]));
                Debug.Log($"[B-106] GC.Alloc control={control}");
                Assert.Greater(control, 0);

                int total = 0;
                foreach (var mode in new[] { CameraMode.Cab, CameraMode.Chase, CameraMode.Cab })
                {
                    if (mode != rig.mode)
                    {
                        int change = GcAllocCounter.Count(() => rig.SetMode(mode));
                        int firstAudio = GcAllocCounter.Count(audioStep);
                        int firstCamera = GcAllocCounter.Count(cameraStep);
                        Debug.Log($"[B-106] switch to {mode} GC.Alloc set={change} audio={firstAudio} camera={firstCamera}");
                    }
                    for (int i = 0; i < 100; i++)
                    {
                        physicsStep();
                        audioStep();
                        cameraStep();
                    }
                    // Keep the pose and engine load changing, but exclude the runner and other callbacks.
                    int physics = 0, sound = 0, camera = 0;
                    for (int i = 0; i < FrameSteps; i++)
                    {
                        physics += GcAllocCounter.Count(physicsStep);
                        sound += GcAllocCounter.Count(audioStep);
                        camera += GcAllocCounter.Count(cameraStep);
                    }
                    Debug.Log($"[B-106] {mode} x{FrameSteps} GC.Alloc physics={physics} audio={sound} camera={camera} rpm={audio.Rpm} km/h={truck.SpeedKmh}");
                    total += physics + sound + camera;
                    Assert.IsTrue(truck.Coupled);
                    Assert.Greater(audio.Rpm, 0f);
                    Assert.Greater(truck.Model.SpeedForward, 0d);
                    Assert.AreSame(engine, audio.Engine);
                    Assert.AreEqual(mode == CameraMode.Cab ? 1f : 0f, audio.InteriorBlend);
                }
                Assert.AreEqual(0, total, "Steady GC.Alloc samples by phase in [B-106] log");
            }
            finally
            {
                Physics.simulationMode = previous;
                if (truck != null) Object.DestroyImmediate(truck.gameObject);
                if (trailer != null) Object.DestroyImmediate(trailer.gameObject);
                Object.DestroyImmediate(view);
                Object.DestroyImmediate(ground);
            }
        }

        [UnityTest]
        public IEnumerator MirrorLateUpdate_WithoutAndWithCameraData_ZeroGcAlloc()
        {
            var root = new GameObject("Mirror GC test");
            bool oldGlobal = RenderTextureMirror.GlobalEnabled;
            bool oldForce = RenderTextureMirror.ForceRender;
            bool oldLegacy = MirrorOverrides.Legacy;
            bool oldSuspended = MirrorOverrides.Suspended;
            bool? oldPost = MirrorOverrides.Post;
            bool? oldShadows = MirrorOverrides.Shadows;
            int? oldMsaa = MirrorOverrides.Msaa;
            try
            {
                RenderTextureMirror.GlobalEnabled = true;
                RenderTextureMirror.ForceRender = true;
                MirrorOverrides.Legacy = false;
                MirrorOverrides.Suspended = false;
                MirrorOverrides.Post = false;
                MirrorOverrides.Shadows = false;
                MirrorOverrides.Msaa = 1;

                var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
                glass.transform.SetParent(root.transform, false);
                var cam = root.AddComponent<Camera>();
                var mirror = root.AddComponent<RenderTextureMirror>();
                mirror.glass = glass.GetComponent<Renderer>();
                mirror.r46Class = 2;
                mirror.main = true;
                mirror.resolutionScale = 0.1f;

                // Invoke the real callback synchronously to exclude render-pipeline and test-runner allocations.
                var lateUpdate = typeof(RenderTextureMirror).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(lateUpdate);
                var tick = (Action)Delegate.CreateDelegate(typeof(Action), mirror, lateUpdate);
                Action frames = () =>
                {
                    for (int i = 0; i < FrameSteps; i++)
                    {
                        MirrorOverrides.Post = (i & 1) != 0;
                        MirrorOverrides.Shadows = (i & 1) != 0;
                        tick();
                    }
                };
                tick();
                Assert.IsNotNull(mirror.Texture);
                const string cameraDataType = "UniversalAdditionalCameraData";
                Assert.IsNull(cam.GetComponent(cameraDataType));
                var texture = mirror.Texture;
                GcAllocCounter.AssertZero(frames, frames, message: "500 mirror updates without URP camera data");
                Assert.IsTrue(cam.allowHDR);
                Assert.AreSame(texture, mirror.Texture);

                // The component can arrive after the first update (e.g. camera rig configuration).
                RenderTextureMirror.ConfigureCheapCamera(cam, 50f, 0.1f, 50f);
                var cameraData = cam.GetComponent(cameraDataType);
                Assert.IsNotNull(cameraData);
                var post = cameraData.GetType().GetProperty("renderPostProcessing");
                var shadows = cameraData.GetType().GetProperty("renderShadows");
                GcAllocCounter.AssertZero(frames, frames, message: "500 mirror updates with URP camera data");
                Assert.IsTrue(cam.allowHDR);
                Assert.AreEqual(true, post.GetValue(cameraData));
                Assert.AreEqual(true, shadows.GetValue(cameraData));
                MirrorOverrides.Post = false;
                MirrorOverrides.Shadows = false;
                tick();
                Assert.IsFalse(cam.allowHDR);
                Assert.AreEqual(false, post.GetValue(cameraData));
                Assert.AreEqual(false, shadows.GetValue(cameraData));
                Assert.AreSame(texture, mirror.Texture);
            }
            finally
            {
                Object.Destroy(root);
                RenderTextureMirror.GlobalEnabled = oldGlobal;
                RenderTextureMirror.ForceRender = oldForce;
                MirrorOverrides.Legacy = oldLegacy;
                MirrorOverrides.Suspended = oldSuspended;
                MirrorOverrides.Post = oldPost;
                MirrorOverrides.Shadows = oldShadows;
                MirrorOverrides.Msaa = oldMsaa;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator TrailerContactShadowRefresh_TridemShadowsOnGround_ZeroGcAlloc()
        {
            var surface = new GameObject("Trailer contact shadow test surface");
            surface.transform.position = Vector3.up * 100f;
            var box = surface.AddComponent<BoxCollider>();
            box.size = new Vector3(10f, 1f, 30f);
            box.center = Vector3.down * 0.5f;
            var root = new GameObject("Trailer contact shadow GC test");
            root.transform.position = surface.transform.position;
            bool oldGlobal = ContactShadowCaster.GlobalEnabled;
            try
            {
                var caster = root.AddComponent<ContactShadowCaster>();
                caster.publishRoadGrime = false;
                caster.groundMask = 1 << surface.layer;
                caster.slabs = new[]
                {
                    new ContactShadowCaster.Slab
                    {
                        centre = new Vector2(0f, -7.5f), halfSize = new Vector2(1f, 2f),
                        undersideY = 0.86f, strength = 0.85f, rows = 4, columns = 3
                    }
                };
                caster.wheels = new ContactShadowCaster.Wheel[6];
                var trailer = VehicleDataAsset.LoadDefault().CreateTrailer();
                for (int i = 0; i < caster.wheels.Length; i++)
                {
                    var wheel = trailer.Wheels[i];
                    var pivot = new GameObject(wheel.Name).transform;
                    pivot.SetParent(root.transform, false);
                    pivot.localPosition = wheel.HardpointLocal.ToUnity() - Vector3.up * (float)wheel.S;
                    caster.wheels[i] = new ContactShadowCaster.Wheel
                    {
                        centre = pivot, radius = (float)wheel.Radius, width = (float)wheel.Tire.Def.widthM
                    };
                }

                ContactShadowCaster.GlobalEnabled = true;
                Physics.SyncTransforms();
                caster.Refresh();
                var pivotToMove = caster.wheels[0].centre;
                Vector3 rest = pivotToMove.localPosition;
                Vector3 raised = rest + Vector3.up * 0.02f;
                Action frames = () =>
                {
                    for (int i = 0; i < FrameSteps; i++)
                    {
                        pivotToMove.localPosition = (i & 1) == 0 ? rest : raised;
                        caster.Refresh();
                    }
                };
                GcAllocCounter.AssertZero(frames, frames, message: "500 tridem shadow updates with asphalt raycasts");
                var timer = System.Diagnostics.Stopwatch.StartNew();
                frames();
                timer.Stop();
                TestContext.WriteLine($"Tridem refresh + one pivot move: {timer.Elapsed.TotalMilliseconds / FrameSteps:F4} ms/update over {FrameSteps} updates");
                Assert.That(caster.LastHits, Is.EqualTo(21));
                Assert.That(caster.LastVertices, Is.EqualTo(39));
                var mesh = root.transform.Find("ContactShadow (runtime)").GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.subMeshCount, Is.EqualTo(1));
                Assert.That(mesh.GetIndexCount(0), Is.EqualTo(84u));

                var strengths = new List<Vector2>();
                mesh.GetUVs(1, strengths);
                Assert.That(strengths.Exists(uv => uv.y > 0f), Is.True);
                box.enabled = false;
                Physics.SyncTransforms();
                caster.Refresh();
                Assert.That(caster.LastHits, Is.Zero);
                mesh.GetUVs(1, strengths);
                foreach (var uv in strengths) Assert.That(uv.y, Is.Zero);
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(surface);
                ContactShadowCaster.GlobalEnabled = oldGlobal;
            }
            yield return null;
        }

#if UNITY_EDITOR
        [Test]
        public void TrailerContactShadow_CoversFeetAtGroundAndClearsWhenStowed()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Generated/Trailer/Trailer_Curtainsider_Art.prefab");
            Assert.That(prefab, Is.Not.Null, "Run TrailerAssetBuilder.BuildBatch first");
            var position = Vector3.up * 100f;
            var surface = new GameObject("Landing gear shadow test surface");
            var root = Object.Instantiate(prefab, position, Quaternion.identity);
            bool oldGlobal = ContactShadowCaster.GlobalEnabled;
            try
            {
                surface.transform.position = position;
                var box = surface.AddComponent<BoxCollider>();
                box.size = new Vector3(10f, 1f, 30f);
                box.center = Vector3.down * 0.5f;
                var visuals = root.GetComponent<TrailerVisuals>();
                var caster = root.GetComponent<ContactShadowCaster>();
                caster.groundMask = 1 << surface.layer;
                ContactShadowCaster.GlobalEnabled = true;
                var model = VehicleDataAsset.LoadDefault().CreateTrailer();
                var gear = model.Def.landingGear;
                Assert.That(visuals.legs, Has.Length.EqualTo(2));
                Physics.SyncTransforms();

                void CheckPose(float footHeight, bool casts)
                {
                    foreach (var foot in visuals.legs)
                    {
                        var p = foot.localPosition;
                        p.y = footHeight;
                        foot.localPosition = p;
                    }
                    caster.Refresh();
                    var mesh = root.transform.Find("ContactShadow (runtime)").GetComponent<MeshFilter>().sharedMesh;
                    var vertices = mesh.vertices;
                    var strengths = new List<Vector2>();
                    mesh.GetUVs(1, strengths);
                    foreach (var foot in visuals.legs)
                    {
                        var center = foot.localPosition;
                        bool found = false;
                        for (int i = 0; i < vertices.Length; i++)
                        {
                            var v = vertices[i];
                            if (strengths[i].y > 0f && Mathf.Abs(v.x - center.x) < 0.35f && Mathf.Abs(v.z - center.z) < 0.4f)
                                found = true;
                        }
                        Assert.That(found, Is.EqualTo(casts), foot.name);
                    }
                }

                CheckPose((float)gear.raisedFootY, false);
                CheckPose((float)gear.loweredFootY, true);
                CheckPose((float)gear.raisedFootY, false);
                var movingFoot = visuals.legs[0];
                var raised = movingFoot.localPosition;
                var lowered = new Vector3(raised.x, (float)gear.loweredFootY, raised.z);
                Action frames = () =>
                {
                    for (int i = 0; i < FrameSteps; i++)
                    {
                        movingFoot.localPosition = (i & 1) == 0 ? lowered : raised;
                        caster.Refresh();
                    }
                };
                GcAllocCounter.AssertZero(frames, frames, message: "500 contact shadow updates while moving a support foot");
                Assert.That(caster.LastHits, Is.EqualTo(23));
                Assert.That(caster.LastVertices, Is.EqualTo(47));
                var mesh = root.transform.Find("ContactShadow (runtime)").GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.GetIndexCount(0), Is.EqualTo(96u));
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(surface);
                ContactShadowCaster.GlobalEnabled = oldGlobal;
            }
        }
#endif

        [UnityTest]
        public IEnumerator ContactShadowRefresh_SameTopology_ZeroGcAlloc_AndResizes()
        {
            var root = new GameObject("Contact shadow GC test");
            bool oldGlobal = ContactShadowCaster.GlobalEnabled;
            try
            {
                var caster = root.AddComponent<ContactShadowCaster>();
                ContactShadowCaster.GlobalEnabled = true;
                caster.groundMask = 0;   // exercise the deterministic fallback plane
                caster.slabs = new[]
                {
                    new ContactShadowCaster.Slab { rows = 1, columns = 2, halfSize = Vector2.one, undersideY = 0.5f, strength = 1f }
                };
                caster.Refresh();
                var filter = root.transform.Find("ContactShadow (runtime)").GetComponent<MeshFilter>();
                var mesh = filter.sharedMesh;
                Assert.AreEqual(4, mesh.vertexCount);
                var indices = mesh.GetIndices(0);
                Assert.AreEqual(6, indices.Length);
                float initialX = mesh.vertices[0].x;
                Action frames = () =>
                {
                    for (int i = 0; i < FrameSteps; i++)
                    {
                        caster.slabs[0].halfSize.x = (i & 1) == 0 ? 1f : 2f;
                        caster.Refresh();
                    }
                };
                GcAllocCounter.AssertZero(frames, frames, message: "500 contact-shadow updates with stable topology");
                Assert.AreEqual(4, mesh.vertexCount);
                CollectionAssert.AreEqual(indices, mesh.GetIndices(0));
                Assert.Less(mesh.vertices[0].x, initialX);
                Assert.AreEqual(Vector3.one * 60f, mesh.bounds.size);

                caster.slabs[0].rows = 2;
                caster.Refresh();
                Assert.AreEqual(6, mesh.vertexCount);
                Assert.AreEqual(12, mesh.GetIndexCount(0));
                caster.slabs[0].rows = 1;
                caster.Refresh();
                Assert.AreEqual(4, mesh.vertexCount);
                CollectionAssert.AreEqual(indices, mesh.GetIndices(0));

                Object.Destroy(filter.gameObject);
                Object.Destroy(mesh);
                yield return null;
                caster.Refresh();
                var replacement = root.transform.Find("ContactShadow (runtime)").GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(4, replacement.vertexCount);
                CollectionAssert.AreEqual(indices, replacement.GetIndices(0));
            }
            finally
            {
                Object.Destroy(root);
                ContactShadowCaster.GlobalEnabled = oldGlobal;
            }
            yield return null;
        }
    }
}
