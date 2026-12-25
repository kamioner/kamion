using System;
using Game.Cameras;
using Game.UI.Driving;
using Game.UI.Layout;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using Game.World.Streaming;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Game.Gameplay
{
    /// <summary>Short, skippable use of the driving camera after settlement. No new camera or audio listener.</summary>
    public sealed class DockReplay : IDisposable
    {
        readonly CourseFinale owner;
        readonly Camera camera;
        readonly CameraRig rig;
        readonly Canvas hud;
        readonly bool hudEnabled, rigEnabled;
        readonly float scale, fov;
        readonly Pose previous;
        readonly double started;
        readonly int firstFrame;
        readonly DockTrailView overlay;
        readonly Vector3[] corners;
        readonly Quaternion overhead;
        readonly VehicleBody truck;
        Quaternion angle;
        Vector3 focus;
        float distance, aspect;
        bool above, stopped;

        public DockReplay(CourseFinale owner, Camera camera, VehicleBody truck, DockTrail trail,
            DockEnvelope.Footprint dock, WorldStreamer ws)
        {
            this.owner = owner;
            this.camera = camera;
            this.truck = truck;
            rig = camera.GetComponent<CameraRig>();
            rigEnabled = rig && rig.enabled;
            var driving = owner.GetComponentInChildren<DrivingHud>(true);
            hud = driving ? driving.GetComponent<Canvas>() : null;
            hudEnabled = hud && hud.enabled;
            previous = new Pose(camera.transform.position, camera.transform.rotation);
            scale = Time.timeScale;
            fov = camera.fieldOfView;
            started = Time.unscaledTimeAsDouble;
            firstFrame = Time.frameCount;

            var trailer = truck.Trailer;
            var tractorBoxes = truck.Model.Def.bodyBoxes;
            var trailerBoxes = trailer.Model.Def.bodyBoxes;
            corners = new Vector3[8 * (tractorBoxes.Length + trailerBoxes.Length)];
            int i = 0;
            AddCorners(tractorBoxes, truck.transform, ref i);
            AddCorners(trailerBoxes, trailer.transform, ref i);
            var yaw = Quaternion.Euler(0, (float)dock.Yaw * Mathf.Rad2Deg, 0);
            overhead = Quaternion.LookRotation(Vector3.down, yaw * Vector3.left);
            overlay = new DockTrailView(camera, trail, dock, ws, yaw);
        }

        void AddCorners(BodyBoxDefinition[] boxes, Transform body, ref int index)
        {
            foreach (var b in boxes)
                for (int i = 0; i < 8; i++)
                    corners[index++] = body.TransformPoint(
                        (float)(b.center.x + ((i & 1) == 0 ? -.5 : .5) * b.size.x),
                        (float)(b.center.y + ((i & 2) == 0 ? -.5 : .5) * b.size.y),
                        (float)(b.center.z + ((i & 4) == 0 ? -.5 : .5) * b.size.z));
        }

        public void Start(VisualElement root)
        {
            UiFocus.Push(owner, null, false);
            Time.timeScale = 0;
            if (hudEnabled) hud.enabled = false;
            if (rigEnabled) rig.enabled = false;
            camera.fieldOfView = 42f;
            root.Add(overlay);
            // Look towards the ramp from the yard. Try the other side, then a steeper angle if a wall intervenes.
            Vector3 outward = overhead * Vector3.right, side = overhead * Vector3.up;
            for (int i = 0; i < 4; i++)
            {
                var offset = outward * .52f + side * (i % 2 == 0 ? 1 : -1) + Vector3.up * (i < 2 ? .4f : 1.2f);
                Frame(Quaternion.LookRotation(-offset, Vector3.up));
                Place(1.05f);
                if (Visible(truck.transform.position) && Visible(truck.Trailer.transform.position - outward * 10)) break;
            }
        }

        bool Visible(Vector3 target)
        {
            if (!UnityEngine.Physics.Linecast(camera.transform.position, target + Vector3.up * 2,
                out var hit, UnityEngine.Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return hit.transform.IsChildOf(truck.transform) || hit.transform.IsChildOf(truck.Trailer.transform);
        }

        // Fit in camera axes. Leave room above and below for the title and key.
        void Frame(Quaternion rotation)
        {
            angle = rotation;
            aspect = camera.aspect;
            var inverse = Quaternion.Inverse(angle);
            var box = new Bounds(inverse * corners[0], Vector3.zero);
            foreach (var p in corners) box.Encapsulate(inverse * p);
            if (above)
                foreach (var p in overlay.Points) box.Encapsulate(inverse * p);
            focus = rotation * box.center;
            var e = box.extents;
            float half = Mathf.Max(e.x / (aspect * .86f), e.y / .70f);
            distance = e.z + half / Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
        }

        void Place(float zoom) => camera.transform.SetPositionAndRotation(
            focus - angle * Vector3.forward * (distance * zoom), angle);

        // LateUpdate: the press has already passed through the input mixer and UI with the payout hidden.
        public bool Continue() => Continue(Time.unscaledTimeAsDouble - started, Time.frameCount != firstFrame && Pressed());

        public bool Continue(double seconds, bool skip)
        {
            if (stopped || !camera || !camera.isActiveAndEnabled) return false;
            var shot = DockSequence.At(seconds, skip, overlay.HasTrail);
            if (shot == DockSequence.Shot.Payout) return false;
            if (!above && shot == DockSequence.Shot.Trail)
            {
                above = true;
                Frame(overhead);
                overlay.ShowTrail();
            }
            if (aspect != camera.aspect)
            {
                Frame(angle);
                overlay.MarkDirtyRepaint();
            }
            Place(above ? 1 : Mathf.SmoothStep(1.05f, 1, (float)(seconds / DockSequence.RampSeconds)));
            return true;
        }

        static bool Pressed()
        {
            // Keyboard.anyKey would miss the second key while the first one is still down.
            foreach (var device in InputSystem.devices)
            {
                if (device is Keyboard keyboard)
                {
                    foreach (var key in keyboard.allKeys)
                        if (key.wasPressedThisFrame) return true;
                }
                else if (device is Gamepad || device is Mouse || device is Joystick)
                    foreach (var control in device.allControls)
                        if (control is ButtonControl button && !(button.parent is StickControl) &&
                            button.wasPressedThisFrame) return true;
            }
            return false;
        }

        public void Dispose()
        {
            if (stopped) return;
            stopped = true;
            Time.timeScale = scale;
            UiFocus.Pop(owner, false);
            if (camera)
            {
                camera.transform.SetPositionAndRotation(previous.position, previous.rotation);
                camera.fieldOfView = fov;
            }
            if (rigEnabled && rig) rig.enabled = true;
            if (hudEnabled && hud) hud.enabled = true;
            overlay.RemoveFromHierarchy();
        }
    }
}
