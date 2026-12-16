using System;
using Game.Core.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class B940Tests
    {
        // EditMode has no assembly reference to Game.UI. Only the public queue API is used.
        readonly Type type = Type.GetType("Game.UI.Navigation.RouteWorkQueue, Game.UI", true);
        object queue;
        T Read<T>(string name) => (T)type.GetProperty(name).GetValue(queue);
        T Call<T>(string name, params object[] args) => (T)type.GetMethod(name).Invoke(queue, args);

        // WORKING_VALUE: synthetic positions in metres, heading, frame budget and burst size.
        long Begin(Vector2 goal) => Call<long>("Begin", new Vector2(10, 0), 90f, goal,
            TruckLimits.Default, false, false, true, null);

        [Test]
        public void NewGoalCancelsAcceptedWorkBeforePublication()
        {
            queue = Activator.CreateInstance(type, 256);
            var graph = NavReachabilityTests.BuildWithOffReach();
            var output = RoutePath.For(graph);
            long old = Begin(new Vector2(200, 150));
            long stale = Read<long>("PageRead");
            Assert.IsTrue(Call<bool>("Supply", old, stale, graph, null));
            Assert.IsFalse(Call<bool>("Supply", old, stale, graph, null));

            var next = new Vector2(100, 200);
            long current = Begin(next);
            long page = Read<long>("PageRead");
            Assert.IsFalse(Call<bool>("Supply", old, stale, graph, null));
            Assert.IsTrue(Call<bool>("Supply", current, page, graph, null));
            Assert.IsFalse(Call<bool>("Tick", old, stale, output));
            Assert.IsTrue(Call<bool>("Tick", current, page, output));
            Assert.IsFalse(Call<bool>("Tick", old, stale, output));
            Assert.AreEqual(next, output.Destination);
            Assert.AreEqual(current, Read<long>("PublishedRevision"));
        }

        [Test]
        public void ReadyBurstGraphChangeAndNewGoalInOneFrame()
        {
            queue = Activator.CreateInstance(type, 256);
            var graph = NavReachabilityTests.BuildWithOffReach();
            var output = RoutePath.For(graph);
            int frame = Time.frameCount, entries = 0, solutions = 0;

            void Burst(long revision, Vector2 goal, int expected)
            {
                long page = Read<long>("PageRead");
                for (int i = 0; i < 8; i++)
                {
                    if (Call<bool>("Supply", revision, page, graph, null)) entries++;
                    if (Call<bool>("Tick", revision, page, output)) solutions++;
                }
                Debug.Log($"B940 frame={frame} revision={revision} page={page} goal={goal} ready=8 entries={entries} solutions={solutions} expanded={Read<int>("TotalExpanded")}");
                Assert.AreEqual(frame, Time.frameCount);
                Assert.AreEqual(PlanStatus.Ok, Read<PlanStatus>("Status"));
                Assert.Greater(Read<int>("TotalExpanded"), 0);
                Assert.AreEqual(revision, Read<long>("PublishedRevision"));
                Assert.AreEqual(goal, output.Destination);
                Assert.AreEqual(expected, entries);
                Assert.AreEqual(entries, solutions);
            }

            var first = new Vector2(200, 150);
            Burst(Begin(first), first, 1);
            graph = NavReachabilityTests.BuildWithOffReach();
            graph.EdgeMaxSpeed[1] = 30;
            long old = Begin(first);
            Burst(old, first, 2);
            long stale = Read<long>("PageRead");
            var next = new Vector2(100, 200);
            long current = Begin(next);
            Assert.IsFalse(Call<bool>("Tick", old, stale, output));
            Burst(current, next, 3);
            Assert.IsFalse(Call<bool>("Supply", old, stale, graph, null));
            Assert.IsFalse(Call<bool>("Tick", old, stale, output));
            Assert.AreEqual(next, output.Destination);
            Assert.AreEqual(current, Read<long>("PublishedRevision"));
        }
    }
}
