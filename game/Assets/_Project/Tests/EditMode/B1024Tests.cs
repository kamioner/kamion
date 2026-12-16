using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class B1024Tests
    {
        // WORKING_VALUE: synthetic points, directed edges and exit numbers.
        static void Plan(RoutePath path, bool insert, bool second)
        {
            path.Clear();
            for (int i = 0; i < 12; i++) path.Add(new Vector2(i, 0), 0, 0);
            path.AddManeuver(2, Maneuver.Roundabout, 0, 2, 0, 7);
            if (insert) path.AddManeuver(5, Maneuver.Right, 0, 0, 0, 9);
            if (second) path.AddManeuver(insert ? 9 : 6, Maneuver.Roundabout, 0, 2, 0, 7);
        }

        static void AssertCleared(ExitFocus focus, RouteGraph graph, RoutePath path)
        {
            Assert.IsFalse(focus.TryRestore(graph, path, out int index, out int point));
            Assert.AreEqual(-1, index);
            Assert.AreEqual(-1, point);
        }

        [TestCase(false, TestName = "B1024_Dyspozytornia_NewPath")]
        [TestCase(true, TestName = "B1024_ListPrzewozowy_ReusedBuffer")]
        public void SecondExitSurvivesInsertionUntilRemoved(bool reuse)
        {
            var graph = new RouteGraph();
            var focus = new ExitFocus();
            var path = new RoutePath(16, 16);
            Plan(path, false, true);
            Assert.IsTrue(focus.TryCapture(graph, path, 1));
            if (!reuse) path = new RoutePath(16, 16);
            Plan(path, true, true);
            Assert.IsTrue(focus.TryRestore(graph, path, out int index, out int point));
            Assert.AreEqual(2, index);
            Assert.AreEqual(9, point);

            Plan(path, true, false);
            AssertCleared(focus, graph, path);
            Plan(path, false, true);
            AssertCleared(focus, graph, path);
            Assert.IsTrue(focus.TryCapture(graph, path, 1));
            AssertCleared(focus, new RouteGraph(), path);
            AssertCleared(focus, graph, path);
        }

        [Test]
        public void OnlyExactMatchesCountTowardsOccurrence()
        {
            var graph = new RouteGraph();
            var focus = new ExitFocus();
            var path = new RoutePath(16, 16);
            Plan(path, false, true);
            Assert.IsTrue(focus.TryCapture(graph, path, 1));
            Plan(path, false, false);
            path.AddManeuver(3, Maneuver.Roundabout, 0, 2, 0, 8);
            path.AddManeuver(4, Maneuver.Right, 0, 2, 0, 7);
            path.AddManeuver(5, Maneuver.Roundabout, 0, 3, 0, 7);
            path.AddManeuver(8, Maneuver.Roundabout, 0, 2, 0, 7);
            Assert.IsTrue(focus.TryRestore(graph, path, out int index, out int point));
            Assert.AreEqual(4, index);
            Assert.AreEqual(8, point);
        }
    }
}
