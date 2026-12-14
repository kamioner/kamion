using System.Collections;
using Game.Controls;
using Game.Core.Navigation;
using Game.Gameplay;
using Game.UI.CabDisplays;
using Game.Vehicle.Physics;
using Game.Vehicle.Runtime;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public class Wave19LapContinuityTests
    {
        // WORKING_VALUE: compressed ADR 0288 itinerary, synthetic metres, timings and streaming budgets.
        static readonly string[] Visits = { "Białystok", "S8", "Jeżewo", "DW671", "Tykocin", "Białystok", "S8" };
        static readonly Vector2[] Points = { new(0,0), new(10,0), new(20,0), new(20,10), new(0,10), new(0,0), new(10,0) };
        GameObject host, start;

        sealed class NoGround : IGroundQuery
        {
            public bool Raycast(Vec3 origin, Vec3 direction, double maxDistance, out GroundHit hit)
            {
                hit = default;
                return false;
            }
        }

        static TileGraph Ring()
        {
            var tiles = new TileData[5];
            string[] sides = { "E", "E", "N", "W", "S" };
            string[] back = { "N", "W", "W", "S", "E" };
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector2 p = Points[i];
                tiles[i] = new TileData
                {
                    id = Visits[i], xmin = p.x - 5, xmax = p.x + (i == 4 ? 15 : 5),
                    ymin = p.y - 5, ymax = p.y + 5, worldMemoryMB = 1,
                    neighbors = new[]
                    {
                        new NeighborData { id = Visits[(i + 4) % 5], side = back[i] },
                        new NeighborData { id = Visits[i + 1], side = sides[i] }
                    }
                };
            }
            return new TileGraph (new TileGraphData { tiles = tiles, corridors = new[] { new CorridorData { id = "B416", tiles = Visits } } });
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Object.Destroy(host);
            Object.Destroy(start);
            yield return null;
            while (SceneManager.GetSceneByName("B416-S8").isLoaded) yield return null;
        }

        [UnityTest]
        public IEnumerator BridgeClosureAndSecondExit()
        {
            var graph = Ring();
            host = new GameObject("B416 tractor");
            start = new GameObject(Visits[0]);
            var root = start.AddComponent<WorldRegionRoot>();
            root.regionId = Visits[0];
            var stream = host.AddComponent<WorldStreamer>();
            stream.vehicle = host.transform;
            stream.decideIntervalS = 0;
            stream.settings = new StreamingSettings { maxSpeedMs = 0, marginM = 1, hysteresisM = 1, currentHysteresisM = 0 };
            int exits = 0;
            Scene CreateRegion(string id)
            {
                if (id == "S8") exits++;
                var scene = SceneManager.CreateScene("B416-" + id);
                var go = new GameObject(id);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<WorldRegionRoot>().regionId = id;
                return scene;
            }
            stream.Init(graph, 0, root, CreateRegion);
            string destination = stream.routeDestination;
            stream.FollowLap(graph.Corridors[0].tiles);
            var truck = host.GetEntityId();
            var id = System.Guid.NewGuid();
            var delivery = new DeliveryFlow(id, "B416");
            Assert.IsTrue(delivery.TryApply(id, 0, DeliveryFlow.Event.Coupled));
            var model = VehicleDataAsset.LoadDefault().CreateModel();
            var ground = new NoGround();
            var cab = new CabDisplaySource();
            CabDisplayState state = default;
            cab.Sample(model, null, false, null, host.transform, null, 0, ref state);
            double initial = state.OdometerKm;
            var path = new RoutePath(Visits.Length, Visits.Length) { RestrCount = 1 };
            path.Restr[0] = new RouteRestriction { S0 = 35, S1 = 45, MaxWeightC = 1200, Exceeded = LimitKind.Weight };
            var warnings = new HudWarning[HudWarnings.MaxShown];
            float metres = 0;
            for (int i = 0; i < Visits.Length; i++)
            {
                Vector2 p = Points[i], previous = Points[Mathf.Max(0, i - 1)];
                for (int frame = 0; frame < 300 && stream.StateOf(Visits[i]) != TileState.Ready; frame++) yield return null;
                Assert.AreEqual(TileState.Ready, stream.StateOf(Visits[i]), Visits[i]);
                float leg = Vector2.Distance(previous, p);
                for (int m = 0; m < leg; m++)
                {
                    model.Step(0.1, new ChassisState { Rotation = Quat.Identity, LinearVelocity = Vec3.Forward * 10 }, default, ground);
                    cab.Sample(model, null, false, null, host.transform, null, model.Time, ref state);
                }
                metres += leg;
                host.transform.position = new Vector3(p.x, 0, p.y);
                var front = new[] { ((double)p.x, (double)p.y) };
                stream.UpdateAxles(front, new[] { ((double)previous.x, (double)previous.y) });
                yield return null;
                yield return null;
                Assert.AreEqual(TileState.Ready, stream.StateOf(Visits[Mathf.Max(0, i - 1)]));
                Assert.AreEqual(i, stream.VisitIndex);
                Assert.AreEqual(i == 6 ? null : Visits[i + 1], stream.NextVisit);
                Assert.AreEqual(destination, stream.routeDestination);
                Assert.AreEqual(truck, stream.vehicle.gameObject.GetEntityId());
                Assert.AreEqual(id, delivery.DeliveryId);
                Assert.AreEqual(DeliveryFlow.Stage.Driving, delivery.Current);
                Assert.AreEqual(metres, (state.OdometerKm - initial) * 1000, 0.001);
                bool ahead = RestrictionScout.OnRoute(path, (float)(state.TripKm * 1000), 10, out var limit, out _);
                int count = HudWarnings.Collect(new HudWarningInput { RoadLimitWeightC = ahead ? limit.MaxWeightC : (ushort)0 }, warnings);
                Assert.AreEqual(i == 3 ? 1 : 0, count);
                if (ahead)
                {
                    Assert.AreEqual(HudWarning.RoadLimitWeight, warnings[0]);
                    Assert.IsFalse(HudWarnings.IsRed(warnings[0]));
                }
                Debug.Log($"[B416] visit={i} region={Visits[i]} truck={truck} delivery={delivery.DeliveryId} stage={delivery.Current} metres={state.TripKm * 1000:F3} D98={ahead} limitCt={limit.MaxWeightC}");
                stream.UpdateAxles(front, front);
                if (i == 2)
                {
                    for (int frame = 0; frame < 300 && stream.StateOf("S8") != TileState.Unloaded; frame++) yield return null;
                    Assert.AreEqual(TileState.Unloaded, stream.StateOf("S8"));
                }
            }
            Assert.AreEqual(2, exits);
            Debug.Log($"[B416] loads={stream.LoadCount} unloads={stream.UnloadCount} S8={exits}");
        }
    }
}
