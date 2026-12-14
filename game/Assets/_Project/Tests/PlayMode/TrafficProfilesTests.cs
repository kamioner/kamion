using System;
using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Gameplay.Traffic.TrafficProfiles;

namespace Game.Tests
{
    public class TrafficProfilesTests
    {
        TrafficFixture scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene != null) yield return scene.Close();
            scene = null;
        }

        // WORKING_VALUE: synthetic limits, speed, lane width and seed.
        [Test]
        public void AccessAndDynamics()
        {
            foreach (var p in new[] { Car, Van, Truck, RegionalBus })
            {
                Assert.IsTrue(p.CanEnter(p.Length, p.Width, p.Height, p.MassKg, p.PeakAxleKg, false, true));
                Assert.IsFalse(p.CanEnter(p.Length, p.Width, p.Height, p.MassKg, p.PeakAxleKg - 1, false, true));
                Assert.AreEqual(p.Type != Kind.Truck,
                    p.CanEnter(20, 3, 5, 50000, 12000, true, true));
            }
            Assert.IsFalse(Truck.CanEnter(20, 3, 5, 50000, 12000, false, false));
            Assert.IsFalse(Van.CanEnter(20, 3, 2, 50000, 12000, false, true));
            Assert.Greater(Van.BrakingDistance(10), Car.BrakingDistance(10));
        }

        [Test]
        public void MissingDimensionsBlockRegistration()
        {
            var traffic = new TrafficTick(1, Time.fixedDeltaTime);
            void Reject(Profile p)
            {
                Assert.Throws<InvalidOperationException>(() =>
                    p.Start(traffic, new TrafficTick.Agent(1, 0, 0), Vector2.zero, Vector2.up));
                Assert.Zero(traffic.Count);
            }
            var p = Car; p.Length = 0; Reject(p);
            p = Van; p.Height = float.NaN; Reject(p);
            p = RegionalBus; p.Width = 0; Reject(p);
            p = Truck; p.Drawbar = 0; Reject(p);
            Reject(default);
        }

        [UnityTest]
        public IEnumerator InnerLaneOnArc()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Roundabout, 103);
            var traffic = new TrafficTick(2, scene.StepSeconds);
            scene.Register(traffic);
            // Smooth the fixture's four radial nodes into a concentric test ring.
            var start = scene.Graph.NodePos[new System.Random(scene.Seed).Next(4)];
            float radius = start.magnitude;
            const float lane = 3.5f;
            Vector2 Left(Vector2 v) => new Vector2(-v.y, v.x);
            var heading = Left(start.normalized);
            var car = Car.Start(traffic, new TrafficTick.Agent(1, 0, 5), start, heading);
            var truck = Truck.Start(traffic, new TrafficTick.Agent(2, 0, 5), start, heading);
            bool Inside(Body body)
            {
                float r = (body.Rear + body.HalfWidth).magnitude;
                return r < radius - lane / 2 && r >= radius - 1.5f * lane;
            }

            int carTicks = 0, truckTicks = 0;
            while (traffic.Agents[0].S < Math.PI * radius)
            {
                scene.Step();
                traffic.Step(scene.Paused, (agents, i) => agents[i].Speed, (agents, speeds, i) => speeds[i]);
                float angle = (float)(traffic.Agents[0].S / radius);
                var pivot = start * Mathf.Cos(angle) + Left(start) * Mathf.Sin(angle);
                var tangent = Left(pivot.normalized);
                car.Sample(pivot, tangent);
                truck.Sample(pivot, tangent);
                if (Inside(car.Tail)) carTicks++;
                if (Inside(truck.Tail)) truckTicks++;
            }
            Assert.Zero(carTicks);
            Assert.Greater(truckTicks, carTicks);
            Assert.Less(truck.RearAxle.magnitude, car.RearAxle.magnitude);
            Assert.AreEqual(Truck.Drawbar, Vector2.Distance(truck.Lead.Rear, truck.RearAxle), .001f);
            Debug.Log(FormattableString.Invariant(
                $"TrafficProfilesTests seed={scene.Seed} ticks={scene.Tick} dt={scene.StepSeconds:F4} carTicks={carTicks} truckTicks={truckTicks} carRadius={car.RearAxle.magnitude:F3} truckRadius={truck.RearAxle.magnitude:F3} PASS"));
            yield return null;
        }
    }
}
