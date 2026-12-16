using System.Collections;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Game.Gameplay.Traffic.TrafficDemand;

namespace Game.Tests
{
    public sealed class TrafficDemandTests
    {
        TrafficFixture scene;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (scene != null) yield return scene.Close();
        }

        [UnityTest]
        public IEnumerator EmptyLanesForOneGameHour()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Straight, 119);
            void Check(Area area, Phase phase, int expected)
            {
                var lane = new TrafficDemand(area);
                int calls = 0;
                bool Admit() { calls++; return true; }
                for (int second = 0; second < 3600; second++)
                    lane.Step(1, phase, Admit);
                Assert.AreEqual(expected, calls);
                Assert.AreEqual(expected, lane.Attempts);
                Assert.Zero(lane.Refused);
                Debug.Log($"TrafficDemandTests seed={scene.Seed} {area} {phase} attempts={calls} refused={lane.Refused}");
            }

            Check(Area.City, Phase.Night, 30);
            Check(Area.City, Phase.OffPeak, 180);
            Check(Area.Village, Phase.Night, 5);
            Check(Area.Village, Phase.OffPeak, 40);
            Check(Area.S8, Phase.Night, 90);
            Check(Area.S8, Phase.OffPeak, 300);
            foreach (var peak in new[] { Phase.MorningPeak, Phase.AfternoonPeak })
            {
                Check(Area.City, peak, 360);
                Check(Area.Village, peak, 80);
                Check(Area.S8, peak, 480);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator BlockedLaneDropsAttemptsIndependently()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Junction, 120);
            var blocked = new TrafficDemand(Area.City);
            var open = new TrafficDemand(Area.City);
            const Phase peak = Phase.MorningPeak;
            int admitted = 0;
            bool Admit() { admitted++; return true; }
            Assert.AreEqual(360, blocked.Step(3600, peak, () => false));
            Assert.AreEqual(360, blocked.Refused);
            Assert.Zero(blocked.Step(9, peak, Admit));
            Assert.AreEqual(1, open.Step(10, peak, Admit));
            Assert.AreEqual(1, blocked.Step(1, peak, Admit));
            Assert.AreEqual(2, admitted);
            Assert.AreEqual(361, blocked.Attempts);
            Debug.Log($"TrafficDemandTests seed={scene.Seed} refused={blocked.Refused} next10s=1");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ScheduledRunsPauseAndTransition()
        {
            scene = new TrafficFixture(TrafficFixture.Layout.Straight, 121);
            var lane = new TrafficDemand(Area.Village);
            bool Admit() => true;
            Assert.Zero(lane.Step(0, Phase.Night, Admit, scheduledDepartures: 1));
            Assert.Zero(lane.Step(1, Phase.Night, Admit, scheduledDepartures: 2));
            Assert.AreEqual(3, lane.Step(3599, Phase.Night, Admit));
            Assert.AreEqual(60, lane.Step(3600, Phase.OffPeak, Admit, next: Phase.MorningPeak, blend: 0.5));
            Debug.Log($"TrafficDemandTests seed={scene.Seed} scheduled=2 night=3 transition=60");
            yield return null;
        }
    }
}
