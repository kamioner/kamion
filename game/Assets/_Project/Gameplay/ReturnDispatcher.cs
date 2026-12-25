using Game.Controls;
using Game.Core.Navigation;
using Game.UI.Layout;
using Game.UI.Navigation;
using Game.Vehicle.Runtime;
using UnityEngine;

namespace Game.Gameplay
{
    // After FirstCourseCoach (70), before both navigation displays (100/110).
    [DefaultExecutionOrder(80)]
    public sealed class ReturnDispatcher : MonoBehaviour
    {
        NavStreamFollower follower;
        MiniMapView map;
        NavVoicePlayer voice;
        VehicleBody truck;
        DeliveryDockAdapter dock;
        DeliveryRecovery.Binding course;
        ReturnLandmarks hints;

        internal void Initialize(NavStreamFollower navigation, MiniMapView mini, NavVoicePlayer player, VehicleBody vehicle)
        {
            follower = navigation;
            map = mini;
            voice = player;
            truck = vehicle;
        }

        void LateUpdate()
        {
            var nav = follower ? follower.nav : null;
            if (!nav) return;
            var terms = follower.ActiveTerms;
            if (course != terms)
            {
                course = terms;
                hints = default;
            }

            if (course == null || course.definition != ReturnLandmarks.Trip || !follower.Settled ||
                follower.Offers?.Active?.Current != DeliveryFlow.Stage.Driving ||
                nav.WithoutGps || !nav.Ready || !nav.HasPosition || nav.Trip?.Id != course.definition || nav.TripPlanning ||
                nav.regionId != "dw678-01" || !truck || !map || !map.CanShowDispatcher ||
                (dock == null && !TryGetComponent(out dock)))
            {
                nav.DispatcherLine = hints.Clear();
                return;
            }

            var gps = nav.Guidance;
            bool speaking = voice && (voice.Speaking || voice.Pending || voice.Queue.Count > 0 || voice.Duck01 > 0f);
            bool busy = speaking || dock.GuideActive || nav.DeliveryDock.HasValue || nav.Restriction.Active ||
                HudPreferences.Current.HintsOff || FullMapView.IsOpen || UiFocus.HasModal;
            if (!busy && gps.HasRoute && gps.Segment > 0)
            {
                var points = nav.Path.Points;
                var dir = points[gps.Segment] - points[gps.Segment - 1];
                var forward = truck.transform.forward;
                busy = forward.x * dir.x + forward.z * dir.y < 0.7f * dir.magnitude;
            }
            nav.DispatcherLine = hints.Tick(gps, nav.AnchorX + nav.Position.x, nav.AnchorY + nav.Position.y,
                truck.SpeedKmh / 3.6f, busy, Time.deltaTime, ref course.landmarksSeen);
        }

        void OnDisable()
        {
            hints.Clear();
            if (follower && follower.nav) follower.nav.DispatcherLine = null;
        }
    }
}
