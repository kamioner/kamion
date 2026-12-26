using System;
using Game.UI.Navigation;
using Game.UI.CabDisplays;
using Game.Vehicle.Runtime;
using Game.Vehicle.Physics;
using UnityEngine;

namespace Game.UI.Skins
{
    // One snapshot per map visit. Offer eligibility still belongs to NavStreamFollower.
    internal sealed class Station : IDisposable
    {
        readonly NavTripsData routes = NavTripsData.LoadDefault();
        readonly NavTripsData jobs;
        readonly NavigationService source;
        public readonly string Region, Clock, Drive, Fuel, Truck, Trailer, Load, Destination;
        public readonly RenderTexture TractorPhoto, TrailerPhoto, Yard;

        public Station(NavigationService nav)
        {
            jobs = CareerCatalog.LoadTrips() ?? new NavTripsData();
            source = nav;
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
                var tractor = BodyBounds(vehicle.transform, vehicle.Model.Def.bodyBoxes);
                TractorPhoto = Photo(camera, tractor, vehicle.transform, false);
                if (trailer)
                {
                    var box = BodyBounds(trailer.transform, trailer.Model.Def.bodyBoxes);
                    TrailerPhoto = Photo(camera, box, trailer.transform, false);
                    if (vehicle.Coupled) tractor.Encapsulate(box);
                }
                Game.Rendering.QualityProfileApplier.MatchPhoto(camera, Camera.main);
                Yard = Photo(camera, tractor, vehicle.transform, true);
            }
            catch { Dispose(); throw; }
            finally { UnityEngine.Object.Destroy(camera.gameObject); }
        }

        public string Pickup(string[] available)
        {
            double nearest = double.PositiveInfinity;
            string label = "Brak dostępnych załadunków";
            foreach (var id in available)
            {
                var job = Job(id);
                if (job == null) continue;
                double x = job.pickupX - source.OfferX, y = job.pickupY - source.OfferY;
                double distance = x * x + y * y;
                if (distance >= nearest) continue;
                nearest = distance;
                label = job.label;
            }
            return label;
        }

        public NavTripData Job(string id) => jobs.Find(id);
        public NavTripData Route(string id) => Job(id) ?? routes.Find(id);
        // ETA and the clock can both change during a frame of driving. Build the
        // day's labels when the HUD is created, including the midnight wrap.
        static readonly string[] Times = BuildTimes();

        static string[] BuildTimes()
        {
            var times = new string[24 * 60];
            for (int i = 0; i < times.Length; i++) times[i] = $"{i / 60:00}:{i % 60:00}";
            return times;
        }

        public static string TimeText(int minutes) => (uint)minutes < Times.Length
            ? Times[minutes] : $"{minutes / 60:00}:{minutes % 60:00}";
        public static string Place(string tile) => PlaceCatalog.Current.Place(tile);

        static Bounds BodyBounds(Transform body, BodyBoxDefinition[] boxes)
        {
            var bounds = new Bounds(body.position, Vector3.zero);
            // Render bounds may also include the light cones. Use chassis geometry in metres.
            foreach (var box in boxes)
            {
                var c = box.center;
                var h = box.size;
                for (int i = 0; i < 8; i++)
                    bounds.Encapsulate(body.TransformPoint(
                        (float)(c.x + ((i & 1) == 0 ? -.5 : .5) * h.x),
                        (float)(c.y + ((i & 2) == 0 ? -.5 : .5) * h.y),
                        (float)(c.z + ((i & 4) == 0 ? -.5 : .5) * h.z)));
            }
            return bounds;
        }

        // WORKING_VALUE framing. These are transient renders of the current scene and rig.
        static RenderTexture Photo(Camera camera, Bounds box, Transform body, bool wide)
        {
            var rt = RenderTexture.GetTemporary(wide ? 1920 : 384, wide ? 1080 : 216, 24);
            camera.targetTexture = rt;
            try
            {
                var direction = body.TransformDirection(new Vector3(1, wide ? .14f : .25f, wide ? .70f : .20f)).normalized;
                var rotation = Quaternion.LookRotation(-direction, Vector3.up);
                float radius = Mathf.Max(1f, box.extents.magnitude);
                var target = box.center - (wide ? rotation * Vector3.right * radius * .39f : Vector3.zero);
                camera.transform.SetPositionAndRotation(target + direction * radius * (wide ? 2.65f : 2.04f), rotation);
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
