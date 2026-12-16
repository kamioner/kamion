using Game.Core.Navigation;
using Game.World.Streaming;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class Wave28B804Tests
    {
        static readonly string[] Plan = { "Białystok", "Knyszyn", "Tykocin", "S8", "Białystok" };

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void FinishRequiresOrderedReturn(bool skipKnyszyn, bool shiftOrigin)
        {
            // WORKING_VALUE: synthetic metres, headings, speed and time step.
            const double east = 900000000.25, north = 800000000.75;
            double originX = east, originZ = north;
            var path = new RoutePath(5, 5) { Count = 5 };
            var points = new[] { Vector2.zero, new Vector2(100, 0), new Vector2(100, 100),
                new Vector2(0, 100), Vector2.zero };
            var cursor = new LapCursor(Plan);
            var baseline = new RouteTracker();
            var ordered = new RouteTracker();
            NavGuidance before = default, after = default;
            int oldEvents = 0, events = 0;

            void Sample(int tile, double x, double z, float heading, int expected, bool finish)
            {
                cursor.TryEnter(Plan[tile]);
                for (int i = 0; i < points.Length; i++)
                {
                    path.Points[i] = new Vector2((float)(east + points[i].x - originX),
                        (float)(north + points[i].y - originZ));
                    path.S[i] = i * 100;
                }
                var pos = new Vector2((float)(east + x - originX), (float)(north + z - originZ));
                bool wasOld = before.Arrived, wasNew = after.Arrived;
                baseline.Update(path, pos, heading, 10, 1, ref before);
                ordered.Update(path, pos, heading, 10, 1, ref after, cursor.VisitIndex, cursor.FinalVisitIndex);
                if (!wasOld && before.Arrived) oldEvents++;
                if (!wasNew && after.Arrived) events++;
                TestContext.WriteLine($"{Plan[tile]} ({x},{z}) visit={cursor.VisitIndex} arrived={before.Arrived}->{after.Arrived} events={oldEvents}->{events}");
                Assert.AreEqual(expected, cursor.VisitIndex);
                Assert.AreEqual(finish, after.Arrived);
            }

            Sample(0, 0, 10, 180, 0, false);
            Assert.IsTrue(before.Arrived);
            Sample(0, 0, 0, 180, 0, false);
            if (!skipKnyszyn) Sample(1, 100, 0, 90, 1, false);
            Sample(2, 100, 100, 0, skipKnyszyn ? 0 : 2, false);
            if (shiftOrigin) { originX += 512; originZ -= 256; }
            Sample(3, 0, 100, 270, skipKnyszyn ? 0 : 3, false);
            Sample(4, 0, 30, 180, skipKnyszyn ? 0 : 4, false);
            Sample(4, 0, 15, 0, skipKnyszyn ? 0 : 4, false);
            Sample(4, 0, 10, 180, skipKnyszyn ? 0 : 4, !skipKnyszyn);
            Sample(4, 0, 0, 180, skipKnyszyn ? 0 : 4, !skipKnyszyn);
            Assert.AreEqual(2, oldEvents);
            Assert.AreEqual(skipKnyszyn ? 0 : 1, events);
        }
    }
}
