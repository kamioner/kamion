using System;
using Game.UI.Navigation;
using Game.UI.CabDisplays;
using Game.Vehicle.Runtime;
using UnityEngine;

namespace Game.UI.Skins
{
    // One snapshot per map visit. Offer eligibility still belongs to NavStreamFollower.
    internal sealed class Station : IDisposable
    {
        readonly NavTripsData routes = NavTripsData.LoadDefault();
        readonly NavTripsData jobs;
        public readonly string Region, Clock, Drive, Fuel, Truck, Trailer, Load, Destination;
        public readonly RenderTexture TractorPhoto, TrailerPhoto, Yard;

        public Station(NavigationService nav)
        {
            var json = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
            jobs = json ? JsonUtility.FromJson<NavTripsData>(json.text) : new NavTripsData();
            Region = Place(nav.regionId);
            Destination = nav.Trip?.Label ?? (nav.HasPin ? nav.NameOf(nav.PinName) : "Bez wyznaczonej trasy");
            var vehicle = nav.truck ? nav.truck.GetComponentInParent<VehicleBody>() :
                UnityEngine.Object.FindAnyObjectByType<VehicleBody>();
            var cab = vehicle ? vehicle.GetComponent<CabScreens>() : null;
            Clock = cab ? TimeText(cab.State.ClockMinutes) : "—";
            Drive = cab ? TimeText(cab.State.DrivingMinutes) : "—";
            Fuel = cab ? $"{cab.Source.FuelLitres:F0} l" : "—";
            Truck = vehicle ? "TRAKT" : "Brak ciągnika";
            var trailer = vehicle ? vehicle.Trailer : null;
            Trailer = !trailer ? "Bez naczepy" : vehicle.Coupled ? "Podłączona" : "Odłączona";
            Load = trailer ? CargoPresets.DisplayNamePl(trailer.Preset) : "—";
            if (!vehicle) return;
            var camera = new GameObject("StationCamera").AddComponent<Camera>();
            camera.enabled = false;
            camera.cullingMask &= ~(1 << 5);
            try
            {
                var tractor = BodyBounds(vehicle.transform);
                TractorPhoto = Photo(camera, tractor, vehicle.transform, false);
                if (trailer)
                {
                    var box = BodyBounds(trailer.transform);
                    TrailerPhoto = Photo(camera, box, trailer.transform, false);
                    if (vehicle.Coupled) tractor.Encapsulate(box);
                }
                Yard = Photo(camera, tractor, vehicle.transform, true);
            }
            finally { UnityEngine.Object.Destroy(camera.gameObject); }
        }

        public NavTripData Job(string id) => jobs.Find(id);
        public NavTripData Route(string id) => Job(id) ?? routes.Find(id);
        public static string TimeText(int minutes) => $"{minutes / 60:00}:{minutes % 60:00}";
        public static string Place(string tile) => tile?.Replace('-', ' ') ?? "—";

        static Bounds BodyBounds(Transform body)
        {
            var bounds = new Bounds(body.position, Vector3.zero);
            foreach (var mesh in body.GetComponentsInChildren<MeshRenderer>())
                if (mesh.enabled && mesh.GetComponentInParent<Rigidbody>() == body.GetComponent<Rigidbody>())
                    bounds.Encapsulate(mesh.bounds);
            return bounds;
        }

        // WORKING_VALUE framing. These are transient renders of the current scene and rig.
        static RenderTexture Photo(Camera camera, Bounds box, Transform body, bool wide)
        {
            var rt = RenderTexture.GetTemporary(wide ? 1920 : 384, wide ? 1080 : 216, 24);
            camera.targetTexture = rt;
            try
            {
                var direction = body.TransformDirection(new Vector3(1, .32f, wide ? .85f : .45f)).normalized;
                var rotation = Quaternion.LookRotation(-direction, Vector3.up);
                float radius = Mathf.Max(1f, box.extents.magnitude);
                var target = box.center - (wide ? rotation * Vector3.right * radius * .42f : Vector3.zero);
                camera.transform.SetPositionAndRotation(target + direction * radius * (wide ? 2.45f : 2f), rotation);
                camera.fieldOfView = 40;
                camera.Render();
                return rt;
            }
            catch { RenderTexture.ReleaseTemporary(rt); throw; }
            finally { camera.targetTexture = null; }
        }

        public void Dispose()
        {
            if (TractorPhoto) RenderTexture.ReleaseTemporary(TractorPhoto);
            if (TrailerPhoto) RenderTexture.ReleaseTemporary(TrailerPhoto);
            if (Yard) RenderTexture.ReleaseTemporary(Yard);
        }
    }
}
