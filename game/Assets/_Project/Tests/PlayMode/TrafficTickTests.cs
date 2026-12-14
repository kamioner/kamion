using System;
using System.Collections;
using System.Text;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine.TestTools;
using Agent = Game.Gameplay.Traffic.TrafficTick.Agent;

namespace Game.Tests
{
    public class TrafficTickTests
    {
        TrafficFixture scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene != null) yield return scene.Close();
            scene = null;
        }

        [UnityTest]
        public IEnumerator StraightOrderAndPause()
        {
            string forward = Run(false);
            yield return scene.Close();
            string reverse = Run(true);
            Assert.AreEqual(forward, reverse);
            UnityEngine.Debug.Log($"TrafficTickTests seed={scene.Seed} forward=reverse PASS\n{forward}");
        }

        string Run(bool reverse)
        {
            // WORKING_VALUE: synthetic seed, IDs, spacing, speeds and pause schedule.
            scene = new TrafficFixture(TrafficFixture.Layout.Straight, 103);
            var random = new Random(scene.Seed);
            var traffic = new TrafficTick(3, scene.StepSeconds);
            scene.Register(traffic);
            var agents = new[] {
                new Agent(42, 10, random.Next(1, 5)),
                new Agent(7, 30, random.Next(1, 5)),
                new Agent(19, 50, random.Next(1, 5))
            };
            if (reverse) Array.Reverse(agents);
            foreach (var agent in agents) traffic.Register(agent);

            var trace = new StringBuilder("tick id requested approved s\n");
            int proposals = 0;
            double Request(ReadOnlySpan<Agent> state, int i)
            {
                proposals++;
                return state[(i + 1) % state.Length].Speed + 1;
            }

            // Synthetic arbitration: highest request wins, lowest ID breaks ties.
            double Resolve(ReadOnlySpan<Agent> state, ReadOnlySpan<double> batch, int i)
            {
                Assert.AreEqual(state.Length, proposals);
                int winner = 0;
                for (int j = 0; j < batch.Length; j++)
                {
                    Assert.AreEqual(state[(j + 1) % state.Length].Speed + 1, batch[j]);
                    if (batch[j] > batch[winner]) winner = j;
                }
                double speed = i == winner ? batch[i] : 0;
                trace.Append(FormattableString.Invariant($"{scene.Tick} {state[i].Id} {batch[i]:R} {speed:R} "));
                return speed;
            }

            for (int step = 0; step < 6; step++)
            {
                scene.Paused = step == 2 || step == 3;
                proposals = 0;
                var before = traffic.Agents.ToArray();
                traffic.Step(scene.Paused, Request, Resolve);
                scene.Step();
                Assert.AreEqual(scene.Tick, traffic.Tick);
                Assert.AreEqual(scene.Paused ? 0 : agents.Length, proposals);
                double distance = 0;
                foreach (var agent in traffic.Agents)
                {
                    var prior = Array.Find(before, a => a.Id == agent.Id);
                    double delta = scene.Paused ? 0 : agent.Speed * scene.StepSeconds;
                    Assert.AreEqual(prior.S + delta, agent.S);
                    Assert.Less(agent.S, (double)scene.Graph.EdgeLength[0]);
                    distance += agent.S - prior.S;
                    trace.Append(FormattableString.Invariant($"[{agent.Id} s={agent.S:R}] "));
                }
                if (scene.Paused) CollectionAssert.AreEqual(before, traffic.Agents.ToArray());
                else Assert.Greater(distance, 0);
                trace.AppendLine(scene.Paused ? "paused" : "committed");
            }
            return trace.ToString();
        }

        [Test]
        public void DuplicateIdAndInvalidLastDecisionLeaveStateIntact()
        {
            // WORKING_VALUE: synthetic state and step.
            var traffic = new TrafficTick(3, 0.1);
            traffic.Register(new Agent(2, 20, 1));
            traffic.Register(new Agent(1, 10, 1));
            Assert.Throws<ArgumentException>(() => traffic.Register(new Agent(2, 30, 0)));
            var before = traffic.Agents.ToArray();
            Assert.AreEqual(1, before[0].Id);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                traffic.Step(false, (s, i) => 1, (s, batch, i) => i == 0 ? batch[i] : double.NaN));
            CollectionAssert.AreEqual(before, traffic.Agents.ToArray());
            Assert.AreEqual(0, traffic.Tick);
            traffic.Step(false, (s, i) => 1, (s, batch, i) => batch[i]);
            Assert.AreEqual(1, traffic.Tick);
        }
    }
}
