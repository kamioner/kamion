using Game.Gameplay;
using Game.Vehicle.Runtime;
using NUnit.Framework;
using UnityEngine;
using L = Game.Gameplay.DrivingLabLayout;

namespace Game.Tests
{
    // WORKING_VALUE synthetic manoeuvres, in metres and m/s.
    public class Wave16ReverseTraceTests
    {
        ReverseTrace.Attempt trace;
        const float X = L.DockBay0X + 2 * L.DockBayPitch;

        [SetUp]
        public void Setup() => trace = new ReverseTrace.Attempt();

        void Move(float offset, float z, float speed = -1)
        {
            trace.Step(new Vector2(X + offset + 1.25f, z), new Vector2(X + offset - 1.25f, z), speed);
        }

        [TestCase(-1, "lewa")]
        [TestCase(1, "prawa")]
        public void FirstIntersectionSurvivesCorrectionUntilStop(int side, string label)
        {
            Move(0, 155);
            Move(-side * 0.8f, 165);
            Move(side, 170);
            Assert.IsNull(trace.Result);
            Move(side, 170, 0);
            Assert.AreEqual(side, trace.Side);
            Assert.AreEqual(3, trace.Bay);
            Assert.AreEqual(160, trace.Hit.y, 0.001);
            Assert.AreEqual(X - side * 1.65f, trace.Hit.x, 0.001);
            StringAssert.Contains(label, trace.Result);
            StringAssert.Contains("24", trace.Result);
        }

        [Test]
        public void TouchAndReturnIsClean()
        {
            Move(0, 152);
            trace.Step(new Vector2(X + 1.65f, 155), new Vector2(X - 1, 155), -1);
            Move(0, 156, 0);
            Assert.Zero(trace.Side);
            StringAssert.Contains("bez przekroczeń", trace.Result);
        }

        [TestCase(149, 0)]
        [TestCase(149.5f, -1)]
        [TestCase(183.5f, -1)]
        [TestCase(183.75f, 0)]
        public void FiniteGuide(float z, int expected)
        {
            Move(0, z);
            Move(1, z, 0);
            Assert.AreEqual(expected, trace.Side);
        }

        [Test]
        public void ForwardClearsAndNewAttemptIsClean()
        {
            Move(0, 151);
            Move(1, 152, 0);
            Assert.IsNotNull(trace.Result);
            Move(1, 151, 1);
            Assert.Zero(trace.Count);
            Assert.IsNull(trace.Result);
            Move(0, 151);
            Move(0, 175, 0);
            Assert.Zero(trace.Side);
            Assert.AreEqual(2, trace.Count);
            Assert.AreEqual(151, trace.Sample(0).left.y);
        }

        [Test]
        public void TrailerBoxUsesKingpinOriginAndRotatesWithBody()
        {
            var model = VehicleDataAsset.LoadDefault().CreateTrailer();
            var box = System.Array.Find(model.Def.bodyBoxes, b => b.name == "Body");
            var rotation = Quaternion.Euler(0, 180, 0);
            var left = rotation * ReverseTrace.Rear(model, -1);
            var right = rotation * ReverseTrace.Rear(model, 1);
            Assert.AreEqual(box.size.x, left.x - right.x, 0.0001);
            Assert.AreEqual(box.size.z / 2 - box.center.z, left.z, 0.0001);
        }
    }
}
