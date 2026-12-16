using System.Collections;
using Game.Core;
using Game.Gameplay.Traffic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    public sealed class TrafficHornTests
    {
        // WORKING_VALUE: synthetic seed, clearance in metres and tick counts.
        const int Seed = 10318, Quiet = 5, Hold = 250;
        const double Margin = 1;
        TrafficFixture scene;
        bool keyboard, hud;

        [SetUp]
        public void Open()
        {
            keyboard = AudioCues.HornHeld;
            hud = AudioCues.HornHudHeld;
            AudioCues.HornHeld = AudioCues.HornHudHeld = false;
            scene = new TrafficFixture(TrafficFixture.Layout.Bay, Seed);
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            AudioCues.HornHeld = keyboard;
            AudioCues.HornHudHeld = hud;
            if (scene != null) yield return scene.Close();
        }

        [UnityTest]
        public IEnumerator LongPressPreservesBay()
        {
            double length = TrafficProfiles.Van.Length, width = TrafficProfiles.Van.Width;
            var drivers = new FollowingController(FollowingController.Clearance, length, length);
            var bay = new TrafficBay(length + Margin, width + Margin, Margin);
            var requests = new[] { (drivers[1], width), (drivers[0], width) };
            drivers[0].WantsExit = drivers[1].WantsExit = true;
            Assert.AreSame(drivers[0], bay.Resolve(requests));

            int checks = 0;
            var horn = new TrafficHorn(Quiet, () => { checks++; return bay.Parked; });
            AudioCues.HornHeld = true;
            for (int i = 0; i < Hold; i++)
            {
                scene.Step();
                Assert.IsFalse(horn.Step(false));
                Assert.AreSame(drivers[0], bay.Owner);
            }
            Assert.AreEqual(1, checks);
            Assert.IsTrue(bay.Enter(drivers[0]));
            AudioCues.HornHeld = false;
            scene.Step();
            Assert.IsFalse(horn.Step(false));
            AudioCues.HornHudHeld = true;
            scene.Step();
            Assert.IsTrue(horn.Step(false));
            Assert.AreEqual(2, checks);
            Assert.AreSame(drivers[0], bay.Owner);
            Debug.Log($"TrafficHornTests seed={scene.Seed} heldTicks={Hold} owner={bay.Owner.Id} checks={checks}");
            yield break;
        }

        [UnityTest]
        public IEnumerator ContinuousThreatRequiresFullQuietInterval()
        {
            var horn = new TrafficHorn(Quiet, () => false);
            int warnings = 0;
            for (int i = 0; i < Hold; i++)
            {
                scene.Step();
                AudioCues.HornHeld = i % Quiet == 0;
                if (horn.Step(true)) warnings++;
                Assert.AreEqual(1, warnings);
            }
            AudioCues.HornHeld = false;
            for (int gap = Quiet - 1; gap <= Quiet; gap++)
            {
                for (int i = 0; i < gap; i++)
                {
                    scene.Step();
                    Assert.IsFalse(horn.Step(false));
                }
                scene.Step();
                bool warned = horn.Step(true);
                Assert.AreEqual(gap == Quiet, warned);
                if (warned) warnings++;
            }
            Debug.Log($"TrafficHornTests seed={scene.Seed} tick={scene.Tick} quiet={Quiet} warnings={warnings}");
            yield break;
        }
    }
}
