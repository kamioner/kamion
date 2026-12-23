using Game.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public sealed class DockApproachTests
    {
        [TestCase(0, 153, true)]
        [TestCase(4, 153, true)]
        [TestCase(5, 153, false)]
        [TestCase(0, 333, false)]
        [TestCase(0, -207, true)]
        public void TractorNeedsPositionAndHeading(float metres, float heading, bool expected)
        {
            Assert.AreEqual(expected, DeliveryDockAdapter.AtReverseStart(Vector2.right * metres, heading, 153f));
        }

        [System.Serializable] class Catalog { public Pose[] trips = null; }
        [System.Serializable] class Pose
        {
            public string id = null;
            public double reverseX = 0, reverseY = 0;
            public float reverseHeadingDeg = 0;
        }

        // First tractor sample of actual0.csv plus the respective region.yaml origin.
        [TestCase("dw669-palety", 775947 - 395.8623, 590079 - 484.964, 218.4859)]
        [TestCase("jezewo-materialy", 751371 - 11.78869, 600319 - 680.8336, 99.83546)]
        [TestCase("etap2-tam", 769803 - 112.7032, 583935 + 332.5992, 153.189)]
        [TestCase("etap2-powrot", 775947 + 247.8519, 590079 - 476.0673, 152.8218)]
        [TestCase("jezewo-powrot", 0, 0, 0)]
        public void AuthoredStartMatchesTrace(string id, double x, double y, double heading)
        {
            var data = Resources.Load<TextAsset>("Nav/cargo_trips.authored");
            var pose = System.Array.Find(JsonUtility.FromJson<Catalog>(data.text).trips, t => t.id == id);
            Assert.AreEqual(x, pose.reverseX, .001);
            Assert.AreEqual(y, pose.reverseY, .001);
            Assert.AreEqual(heading, pose.reverseHeadingDeg, .001);
        }
    }
}
