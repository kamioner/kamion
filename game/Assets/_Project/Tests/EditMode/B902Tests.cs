using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Core.Navigation;
using Game.Gameplay;
using Game.World;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class B902Tests
    {
        // WORKING_VALUE: all geometry, timing, memory and speeds in this fixture.
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        [TestCase(true)]
        [TestCase(false)]
        public void GuidanceOwnsOnlyTheNextVisit(bool active)
        {
            var host = new GameObject("B902");
            var start = new GameObject("Maczka");
            try
            {
                NeighborData Link(string id, string side) => new NeighborData { id = id, side = side };
                TileData Tile(string id, int x, int y, params NeighborData[] links) => new TileData
                {
                    id = id, xmin = x, ymin = y, xmax = x + 2000, ymax = y + 2000,
                    neighbors = links, worldMemoryMB = 1
                };
                var graph = new TileGraph(new TileGraphData { tiles = new[] {
                    Tile("Maczka", 0, 0, Link("S8","E"), Link("Tykocin","N")),
                    Tile("S8", 2000, 0, Link("Maczka","W")),
                    Tile("Tykocin", 0, 2000, Link("Maczka","S"))
                }});
                var root = start.AddComponent<WorldRegionRoot>();
                root.regionId = "Maczka";
                var ws = host.AddComponent<WorldStreamer>();
                ws.vehicle = host.transform;
                ws.settings = new StreamingSettings { maxSpeedMs = 0, marginM = 100,
                    loadTimeS = 8, activationTimeS = 1, cookTimeS = 1 };
                var reads = new List<string>();
                ws.Init(graph, 0, root, id => { reads.Add(id); return default; });
                var follower = host.AddComponent<NavStreamFollower>();
                var sync = typeof(NavStreamFollower).GetMethod("SyncPlan", Private);
                var decide = typeof(WorldStreamer).GetMethod("Decide", Private);
                // Reuse B801's planned trip without a Game.UI assembly reference.
                var trip = active ? typeof(Wave28B801Tests).GetMethod("Trip", BindingFlags.Static |
                    BindingFlags.NonPublic).Invoke(null, new object[] { "S8" }) : null;
                var offers = new OfferAcceptance(new DeliveryLedger("unused"), 0m);
                typeof(NavStreamFollower).GetProperty("Offers").SetValue(follower, offers);
                var id = new Guid("82248243-966e-491a-9b43-e5ffbe95a715");
                var gate = new CompanyDirectory.Gate("S8", "customer", "dock", null, 2500, 1000, 0);
                var directory = new CompanyDirectory(CompanyDirectory.Schema, new[] { gate });
                var destinations = new Dictionary<string, CompanyDirectory.Gate> { ["S8"] = gate };
                if (active)
                {
                    var flow = new DeliveryFlow(id, "S8");
                    Assert.IsTrue(flow.TryApply(id, 0, DeliveryFlow.Event.Coupled));
                    typeof(OfferAcceptance).GetProperty("Active").SetValue(offers, flow);
                }

                host.transform.position = new Vector3(1500, 0, 1000);
                ws.UpdateAxles(new[] { (1500d, 1000d) }, new[] { (1490d, 1000d) });
                var visits = new List<string>();
                void Tick(string step, bool on, int meters)
                {
                    var guide = new NavGuidance { HasRoute = on, OnRoute = on, RouteS = meters };
                    sync.Invoke(follower, new object[] { ws, trip, false, guide, 10f });
                    decide.Invoke(ws, null);
                    var axes = (AxleResidency)typeof(WorldStreamer).GetField("m_Axles", Private).GetValue(ws);
                    var job = follower.Offers.Active;
                    string recipient = null;
                    if (job != null)
                    {
                        var dest = destinations[job.DefinitionId];
                        Assert.IsTrue(directory.TryGetGate(dest.RegionId, dest.CompanyId, dest.GateId, out var entry));
                        recipient = entry.CompanyId;
                    }
                    Assert.AreEqual(active ? "customer" : null, recipient);
                    visits.Add(ws.NextVisit);
                    TestContext.WriteLine($"active={active} {step} GPS=[{ws.NextVisit}] physical=[{string.Join(",", axes.Protected)}] job=[{job?.DefinitionId}] recipient=[{recipient}] reads=[{string.Join(",", reads)}]");
                    CollectionAssert.AreEqual(new[] { 0 }, axes.Protected);
                    Assert.AreEqual(active ? "S8" : null, job?.DefinitionId);
                    Assert.AreEqual(active ? (Guid?)id : null, job?.DeliveryId);
                }
                Tick("before", true, 500);
                Tick("off", false, 500);
                Tick("resume1", true, 600);
                Tick("resume2", true, 600);
                string target = active ? "S8" : null;
                CollectionAssert.AreEqual(new[] { target, null, target, target }, visits);
                CollectionAssert.AreEqual(active ? new[] { "S8" } : Array.Empty<string>(), reads);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                UnityEngine.Object.DestroyImmediate(start);
            }
        }
    }
}
