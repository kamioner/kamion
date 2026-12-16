using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class B937Tests
    {
        // WORKING_VALUE: synthetic metres, headings, speeds and sample times.
        [TestCase(1)]
        [TestCase(2)]
        public void SameExitAfterCompanyStop(int visits)
        {
            var graph = new RouteGraph();
            var path = new RoutePath(8, 8) { ManCount = visits };
            void Point(float x, float y)
            {
                int i = path.Count++;
                path.Points[i] = new Vector2(x, y);
                if (i > 0) path.S[i] = path.S[i - 1] + Vector2.Distance(path.Points[i - 1], path.Points[i]);
            }
            for (int i = 0; i < visits; i++)
            {
                Point(0, 0);
                Point(0, 60);
                path.ManPoint[i] = path.ManEndPoint[i] = path.Count - 1;
                path.ManType[i] = Maneuver.Right;
                Point(600, 60);
                if (i + 1 < visits) Point(600, 0);
            }

            var tracker = new RouteTracker();
            var gd = new NavGuidance();
            var voice = new NavVoiceAnnouncer { LogEnabled = true, Sink = line => TestContext.WriteLine(line) };
            int tick = 0;
            void Sample(float x, float y, float heading = 0, float speed = 0)
            {
                tracker.Update(path, new Vector2(x, y), heading, speed, 1, ref gd);
                TestContext.WriteLine($"t={tick} pos=({x},{y}) hd={heading} v={speed} seg={gd.Segment} s={gd.RouteS} next={gd.Next} m={gd.NextM}");
                voice.Update(graph, path, ref gd, speed, tick++);
            }

            float boundary = 60 - NavVoiceDriver.NowM(0);
            for (int i = 0; i < visits; i++)
            {
                Sample(0, boundary);
                Sample(0, boundary);
                Sample(0, boundary - 0.5f, 0, -0.5f);
                Sample(0, boundary);
                Assert.AreEqual(i, gd.Next);
                Assert.AreEqual(path.ManPoint[i], gd.Segment);
                Assert.AreEqual(i + 1, voice.Announcements);
                Sample(600, 60, 90); // company stop, then destination on the second pass
                if (i + 1 < visits) Sample(600, 0, 180, 5);
            }
            Assert.AreEqual(visits, voice.Announcements);
        }
    }
}
