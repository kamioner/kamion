using System.Collections;
using Game.Core.Navigation;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using PassVehicle = Game.Gameplay.Traffic.TrafficPass.Vehicle;
using Phase = Game.Gameplay.Traffic.TrafficPass.Phase;
using Indicator = Game.Gameplay.Traffic.TrafficPass.Indicator;

namespace Game.Tests
{
    public sealed class TrafficPassTests
    {
        // WORKING_VALUE: synthetic S8 stations, velocities, deadlines and seed.
        const int Seed = 10316;
        TrafficFixture scene;
        TrafficPass pass;
        float Dt => (float)scene.StepSeconds;
        float Front => 20 + 25 * (float)scene.Seconds;
        float Rear => 68 + 15 * (float)scene.Seconds;
        PassVehicle Car => new PassVehicle(pass.LeftFraction > 0.5f ? 0 : 1,
            Front - TrafficProfiles.Car.Length, Front, 25);
        PassVehicle Rig => new PassVehicle(1, Rear, Rear + TrafficProfiles.Truck.Length, 15);

        [SetUp]
        public void Open()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Straight, Seed);
            pass = new TrafficPass(scene.Graph, 0, new TrafficLane.Section(8, 0));
            scene.Register(pass);
            Debug.Log($"TrafficPassTests seed={scene.Seed} test={TestContext.CurrentContext.Test.Name}");
        }

        void S8()
        {
            scene.Graph.EdgeFlags[0] = RouteGraph.FlagOneway;
            scene.Graph.BuildLaneIndex(new[] { new[] { RouteGraph.LaneThrough, RouteGraph.LaneThrough } }, null);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            yield return scene.Close();
        }

        bool Tick(params PassVehicle[] others)
        {
            var before = pass.State;
            bool accepted = pass.Step(1, Car, Rig, others, 400, Dt);
            if (before != pass.State || pass.Brake)
                Debug.Log($"TrafficPassTests tick={scene.Tick} state={pass.State} signal={pass.Signal} " +
                    $"left={pass.LeftFraction:F3} clearance={Car.Rear - Rig.Front:F2} brake={pass.Brake}");
            scene.Step();
            return accepted;
        }

        void Until(Phase phase)
        {
            while (pass.State != phase && scene.Seconds < 14)
            {
                Assert.IsTrue(Tick());
                Assert.IsFalse(pass.Brake);
                if (pass.LeftFraction > 0) Assert.AreEqual(1, pass.Owner);
            }
            Assert.AreEqual(phase, pass.State);
        }

        [Test]
        public void S8SignalsPassesWholeRigAndReturns()
        {
            S8();
            Assert.IsTrue(Tick());
            Assert.AreEqual(Indicator.Left, pass.Signal);
            Assert.AreEqual(0, pass.LeftFraction);
            Assert.IsFalse(pass.Step(2, Car, Rig, default, 400, Dt));
            Until(Phase.Passing);
            Assert.AreEqual(1, pass.LeftFraction);
            Assert.AreEqual(Indicator.Off, pass.Signal);
            Until(Phase.SignalRight);
            Assert.AreEqual(Indicator.Right, pass.Signal);
            Assert.AreEqual(1, pass.LeftFraction);
            Assert.GreaterOrEqual(Car.Rear - Rig.Front, TrafficPass.Gap);
            Until(Phase.Idle);
            Assert.IsNull(pass.Owner);
            Assert.AreEqual(0, pass.LeftFraction);
            Assert.AreEqual(Indicator.Off, pass.Signal);
            Assert.GreaterOrEqual(Car.Rear - Rig.Front, TrafficPass.Gap);
        }

        [Test]
        public void GapTakenBeforeDepartureCancelsBothClaims()
        {
            S8();
            Assert.IsTrue(Tick());
            Assert.IsFalse(Tick(new PassVehicle(0, Front, Front + 5, 25)));
            Assert.IsNull(pass.Owner);
            Assert.AreEqual(Indicator.Off, pass.Signal);
            Assert.AreEqual(0, pass.LeftFraction);
            Assert.IsTrue(pass.Step(2, Car, Rig, default, 400, Dt));
        }

        [Test]
        public void OpposingLaneIsNeverUsed()
        {
            Assert.IsFalse(Tick());
            Assert.IsNull(pass.Owner);
            Assert.AreEqual(Indicator.Off, pass.Signal);
        }

        [Test]
        public void RejectsClosingRearTrafficAndShortKnownRoad()
        {
            S8();
            Assert.IsFalse(Tick(new PassVehicle(0, 0, 4, 35)));
            Assert.IsFalse(pass.Step(1, Car, Rig, default, 200, Dt));
            Assert.IsNull(pass.Owner);
        }

        [Test]
        public void ReturnBlockedAfterSignalHoldsCorridorAndBrakes()
        {
            S8();
            Until(Phase.SignalRight);
            Assert.IsTrue(Tick(new PassVehicle(1, Front, Front + 5, 25)));
            Assert.IsTrue(pass.Brake);
            Assert.AreEqual(1, pass.LeftFraction);
            Assert.AreEqual(1, pass.Owner);
            Until(Phase.Idle);
            Assert.IsNull(pass.Owner);
        }

        [Test]
        public void LostLeftGapAlongsideTruckCannotForceReturn()
        {
            S8();
            Until(Phase.Passing);
            while (Front < Rear && scene.Seconds < 10) Tick();
            Assert.IsTrue(Tick(new PassVehicle(0, Front, Front + 5, 25)));
            Assert.IsTrue(pass.Brake);
            Assert.AreEqual(1, pass.Owner);
            Assert.AreEqual(1, pass.LeftFraction);
        }
    }
}
