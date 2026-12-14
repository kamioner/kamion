using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs, coordinates, offsets and tolerances are synthetic.
    public class S24AxleJointCueTests
    {
        const double Joint = 10000000.25;
        const double Band = 0.0625;

        [Test]
        public void StaggeredContacts_AndNextAxle_EmitOnceEach()
        {
            var first = new AxleJointCue(1, 7, Joint, Band);
            var second = new AxleJointCue(2, 7, Joint, Band);
            Assert.IsNull(first.Sample(Joint - 1, Joint - 2));
            Assert.IsNull(second.Sample(Joint - 3, Joint - 4));
            Assert.IsNull(first.Sample(Joint + 0.25, Joint - 0.75));
            var hit = first.Sample(Joint + 0.75, Joint - 0.25).Value;
            Assert.AreEqual(1, hit.AxleId);
            Assert.AreEqual(7, hit.JointId);
            Assert.AreEqual(1, hit.Direction);
            Assert.IsNull(first.Sample(Joint + 2, Joint + 1));
            Assert.AreEqual(2, second.Sample(Joint + 1, Joint + 1).Value.AxleId);
            Assert.IsNull(second.Sample(Joint + 2, Joint + 2));
        }

        [TestCase(Band)]
        [TestCase(Band * 4)]
        public void BoundaryOscillation_KeepsLastConfirmedSide(double tolerance)
        {
            var cue = new AxleJointCue(1, 7, Joint, tolerance);
            var directions = new List<int>();
            foreach (int step in new[] { 0, -2, -1, 1, 0, -1, 1, 2, 1, -1, 1, -2 })
            {
                double position = Joint + step * tolerance;
                int direction = cue.Sample(position, position)?.Direction ?? 0;
                TestContext.WriteLine($"joint={Joint:R} tolerance={tolerance:R} global={position:R} direction={direction}");
                directions.Add(direction);
            }
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, -1 }, directions);
        }

        static List<AxleJointCue.Impulse> Drive(bool shift)
        {
            var cue = new AxleJointCue(3, 8, Joint, Band);
            var hits = new List<AxleJointCue.Impulse>();
            double origin = Joint - 16;
            double local = 15;
            foreach (int movement in new[] { 0, 2, 0, -2 })
            {
                local += movement;
                if (shift && movement == 0 && local == 17)
                {
                    origin += 64;
                    local -= 64;
                }
                var hit = cue.Sample(origin + local, origin + local);
                if (movement == 0) Assert.IsNull(hit);
                if (hit.HasValue) hits.Add(hit.Value);
            }
            return hits;
        }

        [Test]
        public void RebaseAtRest_PreservesForwardAndReverseImpulses()
        {
            var baseline = Drive(false);
            Assert.AreEqual(2, baseline.Count);
            Assert.AreEqual(1, baseline[0].Direction);
            Assert.AreEqual(-1, baseline[1].Direction);
            CollectionAssert.AreEqual(baseline, Drive(true));
        }
    }
}
