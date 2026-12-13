using System.Reflection;
using Game.Cameras;
using Game.Controls;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Game.Tests
{
    public class G12SeatReturnTests
    {
        static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        [TestCase(4, 3)]
        [TestCase(16, 9)]
        [TestCase(21, 9)]
        public void CenteredCabAfterChase_RestoresSeatEyeAndVerticalFov(int width, int height)
        {
            var root = new GameObject("SeatReturn");
            try
            {
                var dims = new TractorDimensions();
                var truck = Child(root.transform, "Truck", Vector3.zero);
                var cab = Child(truck, "Cab", new Vector3(0f, 1.15f, 3.925f));
                var seat = Child(cab, "HPoint", dims.HPointVehicle - cab.localPosition);
                var eye = Child(cab, "DriverEyePoint", dims.EyePointVehicle - cab.localPosition);
                cab.localRotation = Quaternion.Euler(2f, 0f, 1.5f);

                var cam = Child(root.transform, "Camera", Vector3.zero).gameObject.AddComponent<Camera>();
                cam.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Base;
                cam.aspect = (float)width / height;
                var rig = cam.gameObject.AddComponent<CameraRig>();
                rig.cam = cam;
                rig.target = truck;
                rig.eyeAnchor = eye;
                rig.SetMode(CameraMode.Cab);
                Assert.That(ControlSettings.DefaultCabFovDeg, Is.EqualTo(70f));

                void CheckCab(string phase, float yaw)
                {
                    Vector3 local = seat.InverseTransformPoint(cam.transform.position);
                    Vector3 expected = Vector3.up * dims.driverEyeAboveHPoint
                        + DriverHead.LocalEyePosition(yaw, 0f, Vector3.zero);
                    float error = Vector3.Distance(local, expected);
                    Quaternion gaze = Quaternion.Inverse(seat.rotation) * cam.transform.rotation;
                    float angle = Quaternion.Angle(gaze, DriverHead.LookRotation(yaw, 0f));
                    float fovDelta = cam.fieldOfView - ControlSettings.DefaultCabFovDeg;
                    string sample = $"{width}:{height} {phase} eye_m={local:F6} error_mm={error * 1000:F5} "
                        + $"angle_deg={angle:F5} vertical_deg={cam.fieldOfView:F5} delta_deg={fovDelta:F5}";
                    Debug.Log(sample);
                    Assert.That(cam.aspect, Is.EqualTo((float)width / height).Within(1e-5f), sample);
                    Assert.That(error, Is.LessThan(1e-4f), sample);
                    Assert.That(angle, Is.LessThan(0.01f), sample);
                    Assert.That(fovDelta, Is.EqualTo(0f).Within(1e-4f), sample);
                }

                const float dt = 1f / 60f;
                rig.UpdateCab(dt);
                CheckCab("init", 0f);
                const float sideYaw = 45f;
                rig.AddLookDelta(Vector2.right * (sideYaw / rig.lookDegPerPixel));
                rig.UpdateCab(dt);
                CheckCab("side", sideYaw);

                // SendMessage asserts ShouldRunBehaviour in EditMode. Invoke the real dispatcher directly.
                var lateUpdate = typeof(CameraRig).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(lateUpdate, Is.Not.Null);
                rig.SetMode(CameraMode.Chase);
                lateUpdate.Invoke(rig, null);
                Assert.That(cam.fieldOfView, Is.EqualTo(rig.chaseFov).Within(1e-4f));
                Assert.That(Vector3.Distance(cam.transform.position, eye.position), Is.GreaterThan(1f));

                rig.SetMode(CameraMode.Cab);
                rig.ResetView();
                lateUpdate.Invoke(rig, null);
                CheckCab("center", 0f);
                for (int i = 0; i < 400; i++) rig.UpdateCab(dt);
                CheckCab("settled", 0f);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
