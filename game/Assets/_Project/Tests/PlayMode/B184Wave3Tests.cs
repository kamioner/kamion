using Game.Controls;
using Game.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class B184Wave3Tests
    {
        [Test]
        public void OfficeClockFollowsCabAcrossPauseMidnightAndReapply()
        {
            var go = new GameObject("B184");
            var dusk = LightingPreset.CreateDusk();
            var night = LightingPreset.CreateNight();
            try
            {
                dusk.name = "LP_Dusk";
                night.name = "LP_Night";
                var env = go.AddComponent<EnvironmentLighting>();
                env.presets = new[] { dusk, night };
                env.duskClockHour = 21f;
                env.Apply();
                Assert.That(NightWindows.On, Is.EqualTo(1f), "Requires night windows enabled");
                Check(.05f);
                var clock = new GameClock();
                void Step(double minutes, int expectedMinute, float share)
                {
                    Assert.That(clock.Advance(minutes * 60, 1020), Is.EqualTo(expectedMinute));
                    env.SetOfficeSessionMinutes(clock.Minutes);
                    Check(share);
                    NightWindows.Reapply();
                    Check(share);
                }

                Step(0, 1020, .4f);
                Step(60, 1080, .25f);
                Assert.IsTrue(env.SetPreset("Night"));
                Check(.25f);
                Assert.IsTrue(env.SetPreset("Dusk"));
                Check(.25f);
                Step(.5, 1080, .24875f);
                Step(0, 1080, .24875f);
                Step(59.5, 1140, .1f);
                Step(30, 1170, .05f);
                Step(30, 1200, .05f);
                Step(239, 1439, .05f);
                Step(1, 0, .05f);
                Step(1, 1, .05f);
                Step(419, 420, .05f);
                Step(30, 450, .225f);
                Step(30, 480, .4f);
                env.SetOfficeSessionMinutes(null);
                Check(.05f);
                env.Apply();
                Check(.05f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(dusk);
                Object.DestroyImmediate(night);
            }
        }

        static void Check(float expected)
        {
            Assert.That(NightWindows.Shares.y, Is.EqualTo(expected).Within(1e-5f));
            Assert.That(Shader.GetGlobalVector("_KamionWindows").y, Is.EqualTo(expected).Within(1e-5f));
        }
    }
}
