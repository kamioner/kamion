using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core.Navigation;
using Game.Gameplay;
using Game.UI.Navigation;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    public class B221Wave3Tests
    {
        const string A = "tykocin", B = "synthetic-b";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        readonly List<GameObject> m_Go = new List<GameObject>();
        GameObject New(string name) { var go = new GameObject(name); m_Go.Add(go); return go; }

        [TearDown]
        public void Cleanup()
        {
            m_Go.Reverse();
            foreach (var go in m_Go) Object.DestroyImmediate(go);
            m_Go.Clear();
        }

        static NavTripData Job(string id) => new NavTripData
        {
            id = id, label = id, surveyAccepted = true, cargoPreset = "Cargo24t",
            // WORKING_VALUE: synthetic offer terms for the loaded rig.
            agreedGrosz = 10000, companyId = "test", gateId = "1", grossKg = 38500, maxGrossKg = 40000,
            dockX = 175, dockY = 100, dockWidthM = 4, dockLengthM = 17, dockYawMeasured = true,
            tiles = new[] { A, B }, goalTile = B, goalX = 175, goalY = 100,
            pickupX = 20, pickupY = 100, pickupRadiusM = 5,
            joins = new[] { new NavTripJoin { from = A, to = B, side = "E", x = 100, y = 100 } }
        };

        [Test]
        public void OfferStatusAndOrdinaryButtonAcrossRescans()
        {
            var host = New("Navigation");
            var nav = NavigationService.Install(host, null, null, host.transform, A);
            Assert.IsTrue(nav.Ready);
            var truck = New("Tractor").AddComponent<VehicleBody>();
            var data = VehicleDataAsset.LoadDefault();
            truck.Initialize(data);
            var trailer = New("Trailer").AddComponent<TrailerBody>();
            trailer.Initialize(data, CargoPreset.Empty, truck.Model.MassProps.Mass);
            truck.ConnectTrailer(trailer, true);
            var follower = host.AddComponent<NavStreamFollower>();
            using var company = new DispatchTestCompany(follower);
            follower.nav = nav;
            follower.vehicle = truck.transform;
            var first = Job("synthetic-one");
            var second = Job("synthetic-two");
            var catalog = new NavTripsData { requiredTiles = new[] { A, "stage" }, trips = new[] { first, second } };
            var jobs = typeof(NavStreamFollower).GetField("m_Jobs", Private);
            string missing = null, requested = null;
            bool blocked = false;
            System.Func<string, bool> built = id => id != missing;
            System.Func<NavTripData, NavTrip> create = job =>
            {
                var trip = new NavTrip(job, id => (true, id == A ? 0d : 100d, 100d), strict: true);
                trip.Legs[0].Graph = Eastbound();
                trip.Legs[1].Graph = Eastbound(second: blocked ? RouteGraph.FlagNoTruck : (byte)0);
                trip.SetCurrent(A);
                return trip;
            };
            nav.RequestTrip = id => requested = id;
            nav.RefreshTripChoices = () => typeof(NavStreamFollower).GetMethod("ScanOffers", Private)
                .Invoke(follower, new object[] { built, create, 0d, 100d });
            var map = FullMapView.Create(nav);
            m_Go.Add(map.gameObject);
            map.Open();
            var button = map.GetComponentsInChildren<Button>().Single(b => b.name == "Trip");
            var status = map.GetComponentsInChildren<Text>(true).Single(t => t.name == "OfferStatus");
            var ordinary = nav.TripIds.ToArray();
            Assert.IsNotEmpty(ordinary);
            void Check(string expected)
            {
                map.SendMessage("LateUpdate");
                Assert.IsTrue(status.gameObject.activeInHierarchy);
                Assert.AreEqual(expected, status.text);
                Assert.AreEqual("Cel trasy: brak", button.GetComponentInChildren<Text>().text);
                Assert.IsTrue(button.isActiveAndEnabled && button.interactable);
                requested = null;
                button.onClick.Invoke();
                Assert.AreEqual(ordinary[0], requested);
                map.SendMessage("LateUpdate"); // consume CycleTrip's forced layout before the next planner step
                Debug.Log($"[B-221] {status.text} | Cel trasy: brak -> {requested}");
            }
            void Restart(string expected)
            {
                nav.RefreshTripChoices();
                CollectionAssert.AreEqual(ordinary, nav.TripIds);
                Check(expected);
            }
            void Step() => follower.SendMessage("StepChoices");

            const string absent = "Brak ofert przewozu w tym wydaniu.";
            const string scanning = "Sprawdzanie ofert…";
            const string changed = "Warunki przewozu się zmieniły. Otwórz mapę ponownie.";
            Check(absent);
            jobs.SetValue(follower, catalog);
            missing = "stage";
            Restart(absent);
            missing = B;
            Restart(absent);
            missing = null;
            Restart("Oczekiwanie na pozycję pojazdu.");
            var edge = new Vector2(25, 0);
            nav.SetPoseForTest(edge, 90, 0);
            nav.regionId = B;
            Restart("Jesteś poza placem odbioru.");
            nav.regionId = A;
            nav.SetPoseForTest(edge + Vector2.right, 90, 0);
            Restart("Jesteś poza placem odbioru.");
            nav.SetPoseForTest(edge, 90, 0);
            truck.ConnectTrailer(trailer, false);
            second.pickupX = 60;
            Restart("Na tym placu potrzebujesz innego zestawu.");
            truck.ConnectTrailer(trailer, true);
            second.pickupX = first.pickupX;
            Restart(scanning);
            Step();
            Check(scanning);
            Step();
            Assert.IsTrue(nav.TripChoicesPlanning);
            CollectionAssert.AreEqual(ordinary.Concat(new[] { first.id }), nav.TripIds);
            Check("Dostępna oferta przewozu.");
            truck.ConnectTrailer(trailer, false);
            Step();
            Check(changed);
            CollectionAssert.AreEqual(ordinary, nav.TripIds);
            Restart("Na tym placu potrzebujesz innego zestawu.");
            truck.ConnectTrailer(trailer, true);
            Restart(scanning);
            nav.regionId = B;
            Step();
            Check(changed);
            nav.regionId = A;
            Restart(scanning);
            nav.SetPoseForTest(edge, 91, 0);
            Step();
            Check(changed);
            Restart(scanning);
            nav.SetPoseForTest(edge - Vector2.right, 91, 0);
            Step();
            Check(changed);
            nav.SetPoseForTest(edge, 90, 0);
            blocked = true;
            Restart(scanning);
            for (int i = 0; i < 5; i++) Step();
            Check("Nie udało się wyznaczyć trasy przewozu.");
            blocked = false;
            Restart(scanning);
            for (int i = 0; i < 5; i++) Step();
            Assert.IsFalse(nav.TripChoicesPlanning);
            CollectionAssert.AreEqual(ordinary.Concat(new[] { first.id, second.id }), nav.TripIds);
            Check("Dostępna oferta przewozu.");
            map.Close();
        }
        static RouteGraph Road(Vector2 start, Vector2 junction, Vector2 end, byte first = 0, byte second = 0)
        {
            var g = new RouteGraph
            {
                NodePos = new[] { start, junction, end },
                NodeFlags = new[] { RouteGraph.FlagNodeBoundary, (byte)0, RouteGraph.FlagNodeBoundary },
                EdgeFrom = new[] { 0, 1 }, EdgeTo = new[] { 1, 2 },
                EdgeLength = new[] { Vector2.Distance(start, junction), Vector2.Distance(junction, end) },
                EdgeClass = new byte[2], EdgeFlags = new[] { first, second }, EdgeName = new ushort[2],
                EdgeMaxSpeed = new byte[] { 50, 50 }, EdgeMaxSpeedOsm = new bool[2],
                EdgeStart = new[] { 0, 2, 4 }, Names = new[] { "" },
                Points = new[] { start, junction, junction, end },
            };
            g.BuildAdjacency();
            return g;
        }

        static RouteGraph Eastbound(float y = 0, byte first = 0, byte second = 0) =>
            Road(new Vector2(0, y), new Vector2(50, y), new Vector2(100, y),
                (byte)(RouteGraph.FlagOneway | first), (byte)(RouteGraph.FlagOneway | second));
    }
}
