using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic graph indices, visit numbers, coordinates, distances and speed.
    public class Wave28B805Tests
    {
        static RoutePath Path()
        {
            var path = new RoutePath(8, 8) { ManCount = 2 };
            path.ManType[0] = path.ManType[1] = Maneuver.Left;
            return path;
        }

        [Test]
        public void SeamAndOriginShiftKeepHistoryUntilNextVisit()
        {
            var west = new RouteGraph();
            var east = new RouteGraph();
            var a = Path();
            var b = Path();
            int visit = 0;
            var voice = new NavVoiceAnnouncer();
            voice.ResolveVisit = (g, p, i) =>
                (g == west && i == 1 || g == east && i == 0 ? "junction-A:left" : "junction-B:left", visit);
            int spoken = 0;
            voice.Spoken = (clips, count) => spoken++;
            var gd = new NavGuidance { Next = 1, NextM = 150, Then = -1 };
            voice.Update(west, a, ref gd, 10, 0);
            Assert.AreEqual(1, spoken);
            gd.Next = 0;
            gd.NextM = 10;
            voice.Update(east, b, ref gd, 10, 1);
            b.Points[0] = new Vector2(-500, 300);
            b.Version++;
            voice.Update(east, b, ref gd, 10, 2);
            Assert.AreEqual(1, spoken);
            visit++;
            voice.Update(east, b, ref gd, 10, 3);
            Assert.AreEqual(2, spoken);
            gd.Next = 1;
            voice.Update(west, a, ref gd, 10, 4);
            Assert.AreEqual(2, spoken);
        }

        [Test]
        public void DifferentTurnsWithIdenticalAudioBothQueueAndReplayIsIgnored()
        {
            var driver = new NavVoiceDriver();
            var q = new NavVoiceQueue();
            var g = new RouteGraph();
            var p = Path();
            var gd = new NavGuidance { Next = 0, NextM = 10, Then = -1 };
            Assert.AreEqual(1, driver.Update(g, p, ref gd, 10, q, "A", 0));
            gd.Next = 1;
            Assert.AreEqual(1, driver.Update(g, p, ref gd, 10, q, "B", 0));
            gd.Next = 0;
            Assert.AreEqual(0, driver.Update(g, p, ref gd, 10, q, "A", 0));
            Assert.AreEqual(2, q.Count);
            Assert.IsTrue(q.TryDequeue(out var first));
            Assert.IsTrue(q.TryDequeue(out var second));
            Assert.AreEqual(first, second);
        }
    }
}
